using EasyModbus;
using EvBoxScrewdrivers.JEMS;
using System;
using System.Collections.Concurrent;
using System.IO.Ports;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using static EvBoxScrewdrivers.Save;

namespace EvBoxScrewdrivers
{
    public class MDC26 : ScrewdriverComPort
    {
        public int screwIndex { get; private set; } = 0;

        // FIX #1: LastScrewCount chroniony przez _modbusLock
        private int _lastScrewCount = 0;

        // FIX #6: lock na kliencie Modbus i odczycie LastScrewCount
        private readonly object _modbusLock = new object();

        // FIX #8: CancellationToken do czystego zamknięcia
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();

        private readonly ConcurrentQueue<Tightening> _screwDataQueue = new();
        private readonly object _apiStartLock = new object();
        private bool _apiProcessorRunning = false;

        public MDC26(string com, TextBox textBox) : base(com, textBox)
        {
        }

        // Wywołaj przy zamknięciu aplikacji / okna
        public void Shutdown()
        {
            _cts.Cancel();
        }

        // ==================== DATA RECEIVED ====================
        public override void port_DataReceived(object sender, SerialDataReceivedEventArgs rcvdData)
        {
            if (!Port.IsOpen) return;

            try
            {
                int bytes = Port.BytesToRead;
                if (bytes == 0) return;

                byte[] buffer = new byte[bytes];
                Port.Read(buffer, 0, bytes);

                var receiveData2 = BitConverter.ToString(buffer) + Environment.NewLine;
                displayTextReadIn(receiveData2);

                // FIX: Task.Run z CancellationToken
                _ = ReadAndEnqueueScrewData();
            }
            catch (Exception ex)
            {
                ShowMessageBoxSafe("Błąd odczytu portu RS232: " + ex.Message);
            }
        }

        private readonly SemaphoreSlim _screwReadLock = new(1, 1);

        private async Task ReadAndEnqueueScrewData()
        {
            try
            {
                await _screwReadLock.WaitAsync(_cts.Token);

                try
                {
                    Tightening? data = ReadScrewParameters();

                    if (data != null && !string.IsNullOrEmpty(MainWindow.Barcode))
                    {
                        _screwDataQueue.Enqueue(data);
                        StartApiProcessorIfNeeded();
                    }
                }
                finally
                {
                    _screwReadLock.Release();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                ShowMessageBoxSafe(ex.ToString());
            }
        }

        // ==================== ODCZYT PARAMETRÓW ====================
        private Tightening? ReadScrewParameters()
        {
            lock (_modbusLock)
            {
                try
                {
                    // 1. Odczytujemy rejestry monitoringu zdarzeń (3200 wzwyż)
                    int[] monitoringData = MainWindow.modbusClient.ReadInputRegisters(3200, 14);

                    // 2. Pobieramy status operacji (rejestr 3212)
                    int status = monitoringData[12];

                    // JEŚLI STATUS TO 0, 3, 4 LUB 5 - TO NIE JEST UKOŃCZONE DOKRĘCANIE!
                    // Ignorujemy ten odczyt, bo sterownik raportuje np. przejście silnika w gotowość lub zmianę konfiguracji.
                    if (status != 1 && status != 2)
                    {
                        Save.WriteActualSnToTxt($"[Modbus TCP] Zdarzenie zignorowane. Status operacji wynosi {status} (Brak pełnego cyklu dokręcania).", "debug");
                        return null;
                    }

                    // 3. Zabezpieczenie przed duplikatem tego samego cyklu
                    if (monitoringData[0] == _lastScrewCount && monitoringData[0] != 0)
                        return null;

                    _lastScrewCount = monitoringData[0];

                    // 4. Jeśli przeszliśmy walidację statusu (1 lub 2), mamy pewność, że w rejestrach są ostateczne, poprawne wyniki:
                    int[] presetData = MainWindow.modbusClient.ReadHoldingRegisters(1, 15);

                    // Pobieramy numer bieżącej śruby z rejestru czasu rzeczywistego (rejestr 3310)
                    //  int screwIndexForList = monitoringData[9]; 23.06 działało tylko indeks na odwrót
                    int screwIndexForList = (MainWindow.ScrewsList.Count - 1) - monitoringData[9];
                    //if (screwIndexForList <= 0 || screwIndexForList > MainWindow.ScrewsList.Count)
                    //{
                    //    screwIndexForList = this.screwIndex + 1;
                    //}

                    var tightening = new Tightening
                    {
                        ActivityName = MainWindow.ListOfActivities[MainWindow.CurrentActivity].Name,
                        EventCount = monitoringData[0],          // reg 3200
                        FasteningTime = monitoringData[1],       // reg 3201 (tu już nie będzie 1ms, bo status = 1 lub 2)
                        PresetNumber = monitoringData[2],        // reg 3202
                        TargetTorque = monitoringData[3],        // reg 3203
                        ConvertedTorque = monitoringData[4],     // reg 3204
                        TargetSpeed = monitoringData[5],         // reg 3205
                        A1 = monitoringData[6],                  // reg 3206
                        A2 = monitoringData[7],                  // reg 3207
                        A3 = monitoringData[8],                  // reg 3208
                        ScrewCountValue = screwIndexForList,
                        Error = monitoringData[10],              // reg 3210
                        ForwardOrLoosenig = monitoringData[11],  // reg 3211
                        Status = status,                         // reg 3212
                        SnugTorqueAngle = monitoringData[13],    // reg 3213

                        // Mapowanie danych presetu (1 do 15)
                        TCAMorACTM = presetData[0],
                        Torque = presetData[1],
                        TorqueMin = presetData[2],
                        TargetAngle = presetData[3],
                        MinAngle = presetData[4],
                        MaxAngle = presetData[5],
                        SnugTorue = presetData[6],
                        Speed = presetData[7],
                        FreeFasteningAngle = presetData[8],
                        FreeFasteningSpeed = presetData[9],
                        SoftStart = presetData[10],
                        SeatingPoint = presetData[11],
                        TorqueRisingRate = presetData[12],
                        RampUpSpeed = presetData[13],
                        TorqueCompensation = presetData[14]
                    };

                    this.screwIndex = screwIndexForList;
                    MainWindow.ScrewsList[screwIndexForList] = tightening;

                    MainWindow.MyWindow.Dispatcher.Invoke(() =>
                    {
                        MainWindow.MyWindow.ChangeLabelOnScrew(screwIndexForList + 1);
                    });

                    return tightening;
                }
                catch (Exception ex)
                {
                    ShowMessageBoxSafe("Błąd komunikacji Modbus:\n" + ex.Message);
                    return null;
                }
            }
        }

        // ==================== PROCESOR API ====================
        private void StartApiProcessorIfNeeded()
        {
            lock (_apiStartLock)
            {
                if (_apiProcessorRunning) return;
                _apiProcessorRunning = true;
                Task.Run(() => ProcessApiQueueAsync(_cts.Token), _cts.Token);
            }
        }

        private async Task ProcessApiQueueAsync(CancellationToken ct)
        {
            var api = new JemsEndpointsMethods();

            while (!ct.IsCancellationRequested)
            {
                if (!_screwDataQueue.TryDequeue(out Tightening? data))
                {
                    // FIX #2: Sprawdzenie kolejki pod lockiem żeby nie zgubić elementu
                    // dodanego między TryDequeue a ustawieniem flagi na false
                    lock (_apiStartLock)
                    {
                        if (_screwDataQueue.IsEmpty)
                        {
                            _apiProcessorRunning = false;
                            return;
                        }
                        // Ktoś dodał element tuż przed wejściem w lock – kontynuuj pętlę
                    }
                    continue;
                }

                try
                {
                    // Zapis lokalny (wątek tła – OK)
                 //   Save.SaveCopyLog(MainWindow.Barcode, data.ScrewCountValue - 1, data.ActivityName ?? "");

                    // FIX #3: CheckJobCompleted / ScrewingComplete nie blokują już wątku UI.
                    // Logika API (StartWip, AddMeasurements, CompleteWip) jest wykonywana
                    // na wątku tła. Tylko faktyczne aktualizacje UI idą przez Dispatcher.
                    await MainWindow.MyWindow.CheckJobCompletedAsync(api);
                }
                catch (OperationCanceledException)
                {
                    // Zamknięcie aplikacji – wychodzimy cicho
                    break;
                }
                catch (Exception ex)
                {
                    // FIX #4: MessageBox z wątku tła przez Dispatcher
                    ShowMessageBoxSafe($"Błąd JEMS API (śruba {data.ScrewCountValue}): {ex.Message}");
                }
            }

            lock (_apiStartLock)
            {
                _apiProcessorRunning = false;
            }
        }

        // ==================== HELPER ====================
        // FIX #4: Bezpieczne wyświetlanie MessageBox z dowolnego wątku
        private static void ShowMessageBoxSafe(string message, string title = "Błąd")
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(
                    message,
                    title,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error,
                    MessageBoxResult.OK,
                    MessageBoxOptions.DefaultDesktopOnly);
            });
        }
    }
}