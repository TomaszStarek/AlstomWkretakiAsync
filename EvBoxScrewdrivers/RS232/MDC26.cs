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
    public class MDC26Old : ScrewdriverComPort
    {
        public int screwIndex { get; private set; } = 0;

        private int _lastScrewCount = 0;
        private readonly object _stateLock = new object();
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private readonly ConcurrentQueue<Tightening> _screwDataQueue = new();
        private readonly object _apiStartLock = new object();
        private bool _apiProcessorRunning = false;

        // Bufor do zbierania fragmentowanych danych z portu COM
        private readonly System.Collections.Generic.List<byte> _incomingBuffer = new System.Collections.Generic.List<byte>();

        public MDC26Old(string com, TextBox textBox) : base(com, textBox)
        {
        }

        public void Shutdown()
        {
            _cts.Cancel();
        }

        // ==================== DATA RECEIVED (RS232) ====================
        public override void port_DataReceived(object sender, SerialDataReceivedEventArgs rcvdData)
        {
            if (!Port.IsOpen) return;

            try
            {
                int bytesToRead = Port.BytesToRead;
                if (bytesToRead == 0) return;

                byte[] chunk = new byte[bytesToRead];
                Port.Read(chunk, 0, bytesToRead);

                lock (_stateLock)
                {
                    _incomingBuffer.AddRange(chunk);

                    // Pełna ramka Modbus RTU dla 14 rejestrów (funkcja 04) ma dokładnie 33 bajty:
                    // 1 bajt (ID) + 1 bajt (Funkcja) + 1 bajt (Licznik bajtów danych = 28) + 28 bajtów danych + 2 bajty CRC = 33 bajty
                    while (_incomingBuffer.Count >= 33)
                    {
                        // Szukamy początku poprawnej ramki (ID=01, Funkcja=04, Licznik bajtów=1C)
                        if (_incomingBuffer[0] == 0x01 && _incomingBuffer[1] == 0x04 && _incomingBuffer[2] == 0x1C)
                        {
                            byte[] fullFrame = new byte[33];
                            _incomingBuffer.CopyTo(0, fullFrame, 0, 33);
                            _incomingBuffer.RemoveRange(0, 33);

                            string hexString = BitConverter.ToString(fullFrame) + Environment.NewLine;
                            displayTextReadIn(hexString);

                            // Przetwarzamy wyciętą ramkę danych
                            ParseAndEnqueueRtuFrame(fullFrame);
                        }
                        else
                        {
                            // Jeśli początek bufora to śmieci, usuwamy jeden bajt i szukamy dalej
                            _incomingBuffer.RemoveAt(0);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowMessageBoxSafe("Błąd przetwarzania danych RS232: " + ex.Message);
            }
        }

        // ==================== PARSOWANIE RAMKI MODBUS RTU ====================
        private void ParseAndEnqueueRtuFrame(byte[] frame)
        {
            try
            {
                // Konwersja 28 bajtów danych (od indeksu 3) na 14 rejestrów 16-bitowych (Big Endian)
                int[] monitoringData = new int[14];
                for (int i = 0; i < 14; i++)
                {
                    monitoringData[i] = (frame[3 + i * 2] << 8) | frame[4 + i * 2];
                }

                int status = monitoringData[12]; // Rejestr 3212

                // Filtrujemy zdarzenia - akceptujemy tylko ukończone cykle (1 = OK, 2 = NG)
                if (status != 1 && status != 2)
                {
                    Save.WriteActualSnToTxt($"[RS232] Ignorowanie ramki. Status cyklu wynosi: {status}", "debug");
                    return;
                }

                // Zabezpieczenie przed duplikowaniem tej samej śruby (Licznik cykli - Rejestr 3200)
                if (monitoringData[0] == _lastScrewCount && monitoringData[0] != 0)
                {
                    return;
                }
                _lastScrewCount = monitoringData[0];

                // Pobieramy numer śruby z raportu sterownika (Rejestr 3209)
                int screwIndexForList = monitoringData[9];
                if (screwIndexForList <= 0 || screwIndexForList > MainWindow.ScrewsList.Count)
                {
                    screwIndexForList = this.screwIndex + 1;
                }

                var tightening = new Tightening
                {
                    ActivityName = MainWindow.ListOfActivities[MainWindow.CurrentActivity].Name,
                    EventCount = monitoringData[0],          // reg 3200
                    FasteningTime = monitoringData[1],       // reg 3201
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

                    // Ponieważ pracujemy tylko na RS232 (brak odczytu TCP holding registers), 
                    // przypisujemy wartość domyślną 0 lub stałą dla brakującego w tej ramce TorqueMin.
                    TorqueMin = 0
                };

                this.screwIndex = screwIndexForList;
                MainWindow.ScrewsList[screwIndexForList - 1] = tightening;

                MainWindow.MyWindow.Dispatcher.Invoke(() =>
                {
                    MainWindow.MyWindow.ChangeLabelOnScrew(screwIndexForList);
                });

                if (!string.IsNullOrEmpty(MainWindow.Barcode))
                {
                    _screwDataQueue.Enqueue(tightening);
                    StartApiProcessorIfNeeded();
                }
            }
            catch (Exception ex)
            {
                Save.WriteActualSnToTxt($"Błąd parsowania pól ramki: {ex.Message}", "debug");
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
                    lock (_apiStartLock)
                    {
                        if (_screwDataQueue.IsEmpty)
                        {
                            _apiProcessorRunning = false;
                            return;
                        }
                    }
                    continue;
                }

                try
                {
                    await MainWindow.MyWindow.CheckJobCompletedAsync(api);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    ShowMessageBoxSafe($"Błąd JEMS API (śruba {data.ScrewCountValue}): {ex.Message}");
                }
            }

            lock (_apiStartLock)
            {
                _apiProcessorRunning = false;
            }
        }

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