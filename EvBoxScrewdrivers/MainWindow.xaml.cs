using EasyModbus;
using EvBoxScrewdrivers.Data;
using EvBoxScrewdrivers.JEMS;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.WebSockets;
using System.Reflection.Emit;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using wykrywanie_otworkow_test;
using static EvBoxScrewdrivers.Save;
using static System.Net.Mime.MediaTypeNames;


namespace EvBoxScrewdrivers
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    /// 
    public partial class MainWindow : Window
    {
        private bool WipStarted = false;
        private MDC26 _mdc26;
        public static int CurrentActivity;
        public static ModbusClient modbusClient { get; set; }
        public static ModbusClient modbusClientDPC { get; set; }

        public static int? ModelSelection { get; set; } = 1;

        public static int NumberOfScrews = 0;

        public static List<Tightening> ScrewsList = new List<Tightening>();
        public static List<Tightening> ScrewsListToJEMS = new List<Tightening>();
        public static List<Tightening> HistoryList = new List<Tightening>();
        public static List<Activity> ListOfActivities;
        public static List<DataContainer> containerList = new List<DataContainer>();
        public static string Barcode { get; private set; } = "";

        public static MainWindow MyWindow { get; private set; }

        public static string CheckpointToCheck;

        public static bool CheckTackTime = false;
        public static bool WipStartResult = true;

        private static bool _autoHotKey = false;
        private string _previousBarcode = "";
        private int indexOfScrew;
        private static bool _calibrationMode = false;
        public static string jemsApiToken { get; set; }
        public static DateTime jemsApiTokenTime { get; set; }
        public static string productNumber;
        public static bool tokenRecived;
        public static Thread zapis = null;



        public MainWindow()
        {

            InitializeComponent();
            CurrentActivity = 0;
            MyWindow = this;
            StartSetLabels();

            //testy JEMS

            GetToken();

            //testy JESMS
            try
            {

                modbusClientDPC = new ModbusClient("192.168.1.100", 5000); // definiowanie komunikacji modbus
                modbusClientDPC.ReceiveDataChanged += UpdateReceiveData; // dodanie eventu dla modbus, po zmianie stanu odpalana jest metoda UpdateReceiveData
                modbusClientDPC.Connect(); //start komunikacji
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd podczas nawiązywania połączenia ModbusTCP DPCTouch: " + ex, "Błąd ModbusTcp DPCTOuch", MessageBoxButton.OK, MessageBoxImage.Exclamation, MessageBoxResult.OK, MessageBoxOptions.DefaultDesktopOnly);
            }

            try
            {

                modbusClient = new ModbusClient("192.168.1.105", 5000); // definiowanie komunikacji modbus
                modbusClient.ReceiveDataChanged += new EasyModbus.ModbusClient.ReceiveDataChangedHandler(UpdateReceiveData); // dodanie eventu dla modbus, po zmianie stanu odpalana jest metoda UpdateReceiveData
                modbusClient.Connect(); //start komunikacji
                modbusClient.WriteSingleRegister(4001, 1); // blokowanie wkrętaka, zanim nie zeskanujesz numeru wkrętak nie będzie kręcił
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd podczas nawiązywania połączenia ModbusTCP: " + ex, "Błąd ModbusTcp", MessageBoxButton.OK, MessageBoxImage.Exclamation, MessageBoxResult.OK, MessageBoxOptions.DefaultDesktopOnly);
            }
            if (System.Environment.MachineName.Equals("PLKWIM0T21B4S03") || System.Environment.MachineName.Equals("PLKWIM0T21B4S03")) // definiuje czy druga aplikacja do wkręcania jest potrzebna (dla wkrętaka xs40d) jeśli tak to przesyła numer seryjny do drugiej aplikacji po zakończeniu swoich czynności
            {
                _autoHotKey = true;
                try
                {
                    AutoHotKey.AHKLoadFile();
                }
                catch (Exception)
                {

                    _autoHotKey = false;
                }
            }

            try
            {
                var activityDataList = DownloadJsonFile.OpenJsonFile();
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.Message, "błąd pilku konfiguracyjnego");
            }

            _mdc26 = new MDC26("COM3", textBoxRS); // inicjacja komunikacji po RS232 (wkrętak wysyła tylko informacje o dobrym wkręceniu po RS232) z tego apka wie, że śruba została wkręcona


        }

        // metoda do odpytania o token do komunikacji z JEMS API
        public static async Task GetToken()
        {
            try
            {
                tokenRecived = await JemsApi.GetToken();
                if (tokenRecived) {
                    //MessageBox.Show($"Token obtained at: {jemsApiTokenTime}\nToken: {jemsApiToken}", "Success");

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"MainWindow.GetToken: {ex.Message}", "Error");
            }
        }


        private static string _receiveData = null;

        private void UpdateReceiveData(object sender)
        {
            _receiveData = BitConverter.ToString(modbusClient.receiveData) + System.Environment.NewLine; //.Replace("-", " ")
            if (sender == modbusClientDPC)
            {
                Dispatcher.Invoke(new Action(() => textBoxTCP.Text = $"DPC:{_receiveData}"));
            }
            if (sender == modbusClient)
            {
                Dispatcher.Invoke(new Action(() => textBoxTCP.Text = $"MDC:{_receiveData}"));
            }
            //Thread thread = new Thread(updateReceiveTextBox);
            //thread.Start();

        }

        private void OnKeyDownHandlerBarcode(object sender, KeyEventArgs e) // metoda odpalana po naciśnięciu klawisza 
        {
            TextBox textBox = (TextBox)sender;
            if (e.Key == Key.Return) // jeśli naciśniętym klawiszem jest enter (skaner wysyła enter po końcu zeskanowanych znaków)
            {


                if (CheckTackTime) // dla wkretaka od display assembly sprawdzany jest bufor po klejarce
                {
                    // Zmienione na odczyt z JEMS 
                    //var buforTimeInMinutes = CheckHistoryMes.CheckTackTime(textBox.Text);
                    var buforTimeInMinutes = JemsApi.GetDataRouteStepTimeDifference(textBox.Text, "GLUING");


                    if (buforTimeInMinutes > 48 * 60)  // DIS230200059  48 godzin buforu
                    {
                        // Tu trzeeba zmienić na odczyt z JEMS
                        // co tu jest sprawdzane?

                        //if (!CheckHistoryMes.CheckSetupSheet(textBox.Text, "14935")) //sprawdzanie setup sheet
                        //{
                        //    Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = $"Błąd weryfikacji SetupSheet"));
                        //    Dispatcher.Invoke(new Action(() => labelStatusInfo.Background = System.Windows.Media.Brushes.IndianRed));
                        //    Dispatcher.Invoke(new Action(() => textBox.Text = String.Empty));
                        //    return;
                        //}
                        //else
                        Save.SaveGrn(textBox.Text); // nadawanie loga jeśli wszystko ok

                    }
                    else if (buforTimeInMinutes == 0)
                    {
                        Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = $"Nieprawidłowy czasu buforu!\n Błąd zapytania"));
                        Dispatcher.Invoke(new Action(() => labelStatusInfo.Background = System.Windows.Media.Brushes.IndianRed));
                        Dispatcher.Invoke(new Action(() => textBox.Text = String.Empty));
                        return;
                    }
                    else
                    {
                        Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = $"Nieprawidłowy czasu buforu!\n Pozostało do odczekania: {Math.Round((2880 - buforTimeInMinutes), 1)} minut"));
                        Dispatcher.Invoke(new Action(() => labelStatusInfo.Background = System.Windows.Media.Brushes.IndianRed));
                        Dispatcher.Invoke(new Action(() => textBox.Text = String.Empty));
                        return;
                    }

                }


                if (textBox.Text.Length > 5)
                {
                    JemsEndpointsMethods.measurements2.Clear();
                    JemsEndpointsMethods.measurements2 = new JArray();
                    ScrewsListToJEMS.Clear();
                    if (textBox.Text.ToUpper().Equals("KALIBRACJA")) // jeśli wpiszesz kalibracja to wkrętak przechodzi w tryb kalibracji (ma zdania tak jak widać)
                    {
                        modbusClient.WriteSingleRegister(4008, 9);
                        modbusClient.WriteSingleRegister(4001, 0);
                        modbusClient.WriteSingleRegister(4007, 1);
                        NumberOfScrews = 3;
                        ListOfActivities = new List<Activity>()
                        {
                        new Activity() { Name = "KALIBRACJA_1", CountOfScrews = 3, AnleMin = 0, Preset = 6},
                        new Activity() { Name = "KALIBRACJA_2", CountOfScrews = 3, AnleMin = 0, Preset = 7},
                        new Activity() { Name = "KALIBRACJA_3", CountOfScrews = 3, AnleMin = 0, Preset = 8},
                        new Activity() { Name = "KALIBRACJA_4", CountOfScrews = 3, AnleMin = 0, Preset = 9},
                        new Activity() { Name = "KALIBRACJA_5", CountOfScrews = 3, AnleMin = 0, Preset = 10},
                        };
                        _calibrationMode = true;
                    }
                    else if (textBox.Text.ToUpper().Equals("WERYFIKACJA"))// jeśli wpiszesz weryfikacja to wkrętak przechodzi w tryb weryfikacji (ma zdania tak jak widać). Codzienne sprawdzanie momentu
                    {
                        modbusClient.WriteSingleRegister(4008, 1);
                        modbusClient.WriteSingleRegister(4001, 0);
                        modbusClient.WriteSingleRegister(4007, 1);
                        NumberOfScrews = 3;
                        ListOfActivities = new List<Activity>()
                        {
                        new Activity() { Name = "WERYFIKACJA_1", CountOfScrews = 3, AnleMin = 0, Preset = 1},
                        };
                        _calibrationMode = true;
                    }
                    else
                        _calibrationMode = false;

                    bool IsNeedToChangeModel = false; // czy model się zmienił

                    textBox.Text = Regex.Replace(textBox.Text, @"\s+", string.Empty); // usuwa białe znaki z tekstu
                    Barcode = textBox.Text;
                    if (!_calibrationMode)
                    {
                        var api = new JemsEndpointsMethods();
                        JemsEndpointsMethods.Id = 0;
                        JemsEndpointsMethods.MaterialName = "";

                        if (!api.WipId(Barcode))  //pobieranie id i materialName
                        { //jeśli fail to wywala błąd
                            labelStatusInfo.Content = $"Sprawdź historię w JEMS!\nBłąd pobierania WipId:{JemsEndpointsMethods.Id}, sn:{MainWindow.Barcode}";
                            labelStatusInfo.Background = System.Windows.Media.Brushes.IndianRed;
                            textBox.Text = string.Empty;
                            return;
                        }

                        IsNeedToChangeModel = GetActivities.GetBoardDataAndChooseActivitiesToDoThenReturnIsNeedToChangeModel(Barcode, ChargerImage, labelStatusInfo, textBox);
                        
                        if (ListOfActivities is null || ListOfActivities.Count == 0)
                        {
                            labelStatusInfo.Content = $"Brak zdefiniowanych zadań!\n Id:{JemsEndpointsMethods.Id}, sn:{MainWindow.Barcode}";
                            return;
                        }


                     //   api.OperationHistories(); niepotrzebne

                        if (!ListOfActivities[0].SentInJems )
                        {
                            if (api.OkToStart($"{ListOfActivities[0].Name}"))
                            {
                                var res = api.StartWip(MainWindow.Barcode, $"{ListOfActivities[0].Name}"); // startuje Wip
                                if (!res)
                                { // jeśli fail wywala błąd
                                    WipStarted = false;
                                    labelStatusInfo.Content = $"Sprawdź historię w JEMS!\nBłąd Wip Start Id:{JemsEndpointsMethods.Id}, sn:{MainWindow.Barcode}";
                                    labelStatusInfo.Background = System.Windows.Media.Brushes.IndianRed;
                                    textBox.Text = string.Empty;
                                    MainWindow.ScrewsList.Clear();
                                    return;
                                }
                                WipStarted = true;
                            }
                            else //jeśli okToStart jest fail wywala błąd
                            {
                                ScrewsList.Clear();
                                Dispatcher.Invoke(new Action(() => textBox.Text = String.Empty));
                                Dispatcher.Invoke(new Action(() => labelStatusInfo.Background = System.Windows.Media.Brushes.IndianRed));
                                Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = "Sprawdź historię w JEMS!\nBłąd przy sprawdzaniu okToStart!"));
                                return;
                            }
                        }

                        // IsNeedToChangeModel = GetActivities.GetBoardDataAndChooseActivitiesToDoThenReturnIsNeedToChangeModel(Barcode, ChargerImage, labelStatusInfo, textBox);
                    }
                    if (ListOfActivities is null)
                    {
                        labelStatusInfo.Content = $"Brak zdefiniowanych zadań!\n Id:{JemsEndpointsMethods.Id}, sn:{MainWindow.Barcode}";
                        return;
                    }

                    //var api = new JemsEndpointsMethods();
                    //var regexString = Regex.Replace(MainWindow.ListOfActivities[MainWindow.CurrentActivity].Name, @"\s+", string.Empty);
                    //if (!api.OkToStart($"{"PLKWIM0T21B4S01"}_{regexString.Substring(regexString.Length - 2)}_S01"))
                    //{

                    //}
                    if (ListOfActivities.Count > 0)
                        NumberOfScrews = ListOfActivities.FirstOrDefault().CountOfScrews;
                    else
                        return;

                    ScrewsList.Clear();

                    var sqrewNumber = 0;
                    indexOfScrew = 0;
                    foreach (var item in ListOfActivities) // wypełnia listę śrub zgodnie z listą aktywności
                    {
                        sqrewNumber += item.CountOfScrews;
                    }

                    for (int i = 0; i < NumberOfScrews; i++)
                    {
                        ScrewsList.Add(new Tightening());
                    }

                    if (!_previousBarcode.Equals(Barcode) && _previousBarcode.Length > 1)
                    {
                        HistoryList.Clear();

                    }
                    CheckIsItReapeated(true);

                    StartSetLabels();

                    IsNeedToChangeModel = true;  // allways change models

                    if (IsNeedToChangeModel) // jesli zmienił się model wkrętaka to aplikacja zmienia program na DPC touch (wchodzi w tryb testowy i odpowiedznio wysterowuje wyjścia)
                    {
                        // Najpierw sprawdzamy czy klient DPC istnieje i jest połączony
                        if (modbusClientDPC == null || !modbusClientDPC.Connected)
                        {
                            Dispatcher.Invoke(() =>
                            {
                                labelStatusInfo.Content = "Brak połączenia z DPCTouch!\nSprawdź połączenie i uruchom ponownie.";
                                labelStatusInfo.Background = Brushes.Red;
                            });

                            // Opcjonalnie: próba ponownego połączenia
                            // TryReconnectDPC();
                            return;
                        }

                        if (!ChooseProgramInDPC.SendRegisters(modbusClientDPC, (int)ModelSelection))
                        {
                            Dispatcher.Invoke(new Action(() => textBox.Text = String.Empty));
                            Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = "Błąd przy wysłaniu komendy DPC \n Zeskanuj produkt jeszcze raz!"));
                            return;
                        }

                        if (modbusClient == null || !modbusClient.Connected)
                        {
                            Dispatcher.Invoke(() =>
                            {
                                labelStatusInfo.Content = "Brak połączenia z MDC!\nSprawdź połączenie i uruchom ponownie.";
                                labelStatusInfo.Background = Brushes.Red;
                            });

                            // Opcjonalnie: próba ponownego połączenia
                            // TryReconnectDPC();
                            return;
                        }

                        if (!ChooseProgramInDPC.SendRegistersMDC(modbusClient, (int)ModelSelection))
                        {
                            Dispatcher.Invoke(new Action(() => textBox.Text = String.Empty));
                            Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = "Błąd przy wysłaniu komendy wyboru modelu! \n Zeskanuj produkt jeszcze raz!"));
                            return;
                        }


                    }



                    Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = $"{ListOfActivities[CurrentActivity].Name}\nWkręć śruby!"));
                    Dispatcher.Invoke(new Action(() => labelStatusInfo.Background = System.Windows.Media.Brushes.Yellow));
                    Dispatcher.Invoke(new Action(() => textBox.IsEnabled = false));
                }
                else
                {
                    Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = "Podaj poprawny barkod!"));
                    Dispatcher.Invoke(new Action(() => labelStatusInfo.Background = System.Windows.Media.Brushes.IndianRed));
                    Dispatcher.Invoke(new Action(() => textBox.Text = String.Empty));
                }

            }
        }

        private void StartSetLabels()
        {

            for (int i = 1; i <= 28; i++) // maskymalnie 14 śrub -> tyle jest kontrolek
            {
                string labelName = "";
                System.Windows.Controls.Label label = null;
                Dispatcher.Invoke(new Action(() => labelName = string.Format("labelScrew{0}", i)));
                Dispatcher.Invoke(new Action(() => label = (System.Windows.Controls.Label)this.FindName(labelName)));

                if (NumberOfScrews >= i) // w zależności ile mamy śrub do wkręcenia, tyle wyświetlamy kontrolek
                {
                    Dispatcher.Invoke(new Action(() => label.Visibility = Visibility.Visible));
                    Dispatcher.Invoke(new Action(() => label.Content = $"Śruba {i} czeka na wkręcenie"));
                    Dispatcher.Invoke(new Action(() => label.Background = Brushes.LightGray));

                }
                else // nadmiarowe są niewidoczne
                {
                    Dispatcher.Invoke(new Action(() => label.Visibility = Visibility.Hidden));
                }

            }
            Dispatcher.Invoke(new Action(() => textBoxBarcode.Focus()));

        }
        public void ChangeLabelOnScrew(int screwNumber) // po wkręceniu śruby w zależności która to śruba, stan kontrolki jest zmieniany
        {

            switch (screwNumber) // w zależności od numeru śruby zmieniana jest odpowiednia kontorlka
            {
                case 1:
                    Dispatcher.Invoke(new Action(() => labelScrew1.Content = "Śruba 1 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew1.Background = Brushes.LawnGreen));
                    break;
                case 2:
                    Dispatcher.Invoke(new Action(() => labelScrew2.Content = "Śruba 2 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew2.Background = Brushes.LawnGreen));
                    break;
                case 3:
                    Dispatcher.Invoke(new Action(() => labelScrew3.Content = "Śruba 3 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew3.Background = Brushes.LawnGreen)); ;
                    break;
                case 4:
                    Dispatcher.Invoke(new Action(() => labelScrew4.Content = "Śruba 4 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew4.Background = Brushes.LawnGreen));
                    break;
                case 5:
                    Dispatcher.Invoke(new Action(() => labelScrew5.Content = "Śruba 5 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew5.Background = Brushes.LawnGreen));
                    break;
                case 6:
                    Dispatcher.Invoke(new Action(() => labelScrew6.Content = "Śruba 6 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew6.Background = Brushes.LawnGreen));
                    break;
                case 7:
                    Dispatcher.Invoke(new Action(() => labelScrew7.Content = "Śruba 7 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew7.Background = Brushes.LawnGreen));
                    break;
                case 8:
                    Dispatcher.Invoke(new Action(() => labelScrew8.Content = "Śruba 8 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew8.Background = Brushes.LawnGreen));
                    break;
                case 9:
                    Dispatcher.Invoke(new Action(() => labelScrew9.Content = "Śruba 9 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew9.Background = Brushes.LawnGreen));
                    break;
                case 10:
                    Dispatcher.Invoke(new Action(() => labelScrew10.Content = "Śruba 10 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew10.Background = Brushes.LawnGreen));
                    break;
                case 11:
                    Dispatcher.Invoke(new Action(() => labelScrew11.Content = "Śruba 11 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew11.Background = Brushes.LawnGreen));
                    break;
                case 12:
                    Dispatcher.Invoke(new Action(() => labelScrew12.Content = "Śruba 12 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew12.Background = Brushes.LawnGreen));
                    break;
                case 13:
                    Dispatcher.Invoke(new Action(() => labelScrew13.Content = "Śruba 13 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew13.Background = Brushes.LawnGreen));
                    break;
                case 14:
                    Dispatcher.Invoke(new Action(() => labelScrew14.Content = "Śruba 14 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew14.Background = Brushes.LawnGreen));
                    break;
                case 15:
                    Dispatcher.Invoke(new Action(() => labelScrew15.Content = "Śruba 15 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew15.Background = Brushes.LawnGreen));
                    break;
                case 16:
                    Dispatcher.Invoke(new Action(() => labelScrew16.Content = "Śruba 16 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew16.Background = Brushes.LawnGreen));
                    break;
                case 17:
                    Dispatcher.Invoke(new Action(() => labelScrew17.Content = "Śruba 17 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew17.Background = Brushes.LawnGreen));
                    break;
                case 18:
                    Dispatcher.Invoke(new Action(() => labelScrew18.Content = "Śruba 18 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew18.Background = Brushes.LawnGreen));
                    break;
                case 19:
                    Dispatcher.Invoke(new Action(() => labelScrew19.Content = "Śruba 19 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew19.Background = Brushes.LawnGreen));
                    break;
                case 20:
                    Dispatcher.Invoke(new Action(() => labelScrew20.Content = "Śruba 20 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew20.Background = Brushes.LawnGreen));
                    break;
                case 21:
                    Dispatcher.Invoke(new Action(() => labelScrew21.Content = "Śruba 21 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew21.Background = Brushes.LawnGreen));
                    break;
                case 22:
                    Dispatcher.Invoke(new Action(() => labelScrew22.Content = "Śruba 22 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew22.Background = Brushes.LawnGreen));
                    break;
                case 23:
                    Dispatcher.Invoke(new Action(() => labelScrew23.Content = "Śruba 23 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew23.Background = Brushes.LawnGreen));
                    break;
                case 24:
                    Dispatcher.Invoke(new Action(() => labelScrew24.Content = "Śruba 24 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew24.Background = Brushes.LawnGreen));
                    break;
                case 25:
                    Dispatcher.Invoke(new Action(() => labelScrew25.Content = "Śruba 25 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew25.Background = Brushes.LawnGreen));
                    break;
                case 26:
                    Dispatcher.Invoke(new Action(() => labelScrew26.Content = "Śruba 26 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew26.Background = Brushes.LawnGreen));
                    break;
                case 27:
                    Dispatcher.Invoke(new Action(() => labelScrew27.Content = "Śruba 27 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew27.Background = Brushes.LawnGreen));
                    break;
                case 28:
                    Dispatcher.Invoke(new Action(() => labelScrew28.Content = "Śruba 28 OK"));
                    Dispatcher.Invoke(new Action(() => labelScrew28.Background = Brushes.LawnGreen));
                    break;
                default:
                    break;

            }

        }

        public void CheckIsItReapeated(bool FirstRun)
        {
            var registerToWrite = ListOfActivities[CurrentActivity].Preset switch   // w zależności który preset jest w liście aktywności wybierany jest odpowiedni rejestr do wysterowania 
            {
                1 => 5,
                2 => 20,
                3 => 35,
                4 => 50,
                5 => 65,
                6 => 80,
                _ => 5
            };


            if (HistoryList.Count > indexOfScrew) // jeśli śruba już była wkręcana, w poprzednim skanowaniu (drugi raz zeskanowano ten sam numer) to minimalna liczba obrotów jest równa 0
            {
                modbusClient.WriteSingleRegister(registerToWrite, 0);
            }
            else
            {
                modbusClient.WriteSingleRegister(registerToWrite, ListOfActivities[CurrentActivity].AnleMin); // jeśli to pierwszy raz to ustawiamy minimalną liczbę obrotów w zależności od listy aktywności
                if (!FirstRun)
                    HistoryList.Add(new Tightening());
            }

            //  name_list2 = new List<string>(name_list1);
            int index = _mdc26.screwIndex;
            if (index > 0)
                index--;
            if (!FirstRun) // sprawdzanie czy jest potrzeba archiwizowania ostatniego wkręcania śruby
            {
                HistoryList[indexOfScrew] = new Tightening()
                {
                    EventCount = ScrewsList[index].EventCount,
                    ConvertedTorque = ScrewsList[index].ConvertedTorque,
                    A1 = ScrewsList[index].A1,
                    A2 = ScrewsList[index].A2,
                    A3 = ScrewsList[index].A3,
                };                        //ScrewsList[index];
                indexOfScrew++;
            }

        }
        // ============================================================
        //  MainWindow – poprawione metody CheckJobCompleted i ScrewingComplete
        //
        //  ZMIANY:
        //  - Usunięto "|| true" z warunków SentInJems
        //  - Wywołania HTTP (StartWip, AddMesurements, CompleteWip) przeniesione
        //    do Task.Run() – nie blokują już wątku UI
        //  - MessageBox przez Dispatcher (jeśli wywoływane z wątku tła)
        //  - Statyczne JemsEndpointsMethods.measurements2 czyszczone bezpiecznie
        // ============================================================

        // WAŻNE: ScrewingComplete jest teraz async Task – zmień sygnaturę w całej klasie.
        // CheckJobCompleted wołaj przez: await CheckJobCompletedAsync(api);
        // lub zostaw synchroniczne ale wtedy HTTP nadal blokuje – patrz komentarz niżej.
        private readonly SemaphoreSlim _jobCompleteLock = new SemaphoreSlim(1, 1);

        public async Task CheckJobCompletedAsync(JemsEndpointsMethods api)
        {
            await _jobCompleteLock.WaitAsync();

            try
            {
                    File.AppendAllText("debug.txt",
                    $"{DateTime.Now} ScrewingComplete START\r\n");

                    CheckIsItReapeated(false);

                    int i = 0;
                    foreach (var item in ScrewsList)
                    {
                        if (item.Status == 1)
                            i++;
                    }

                    File.AppendAllText("debug.txt",
                        $"{DateTime.Now} Status={i}/{NumberOfScrews}\r\n");


                    if (i == NumberOfScrews)
                    {
                        File.AppendAllText("debug.txt",
                            $"{DateTime.Now} ALL SCREW OK\r\n");

                    // FIX: ScrewingComplete robi wywołania HTTP – odpal na wątku tła
                    // żeby nie blokować wątku UI (który woła tę metodę przez Dispatcher.Invoke)
                    // // await Task.Run(() => ScrewingComplete(api));
                        await Task.Run(() => ScrewingComplete(api));

                        File.AppendAllText("debug.txt",
                                $"{DateTime.Now} SCREQCOMPLETE FINISHED\r\n");

                        if (Barcode.Length > 1)
                            CheckIsItReapeated(true);
                    }
            }
            finally
            {
                _jobCompleteLock.Release();
            }
        }

        public void ScrewingComplete(JemsEndpointsMethods api)
        {
            File.AppendAllText("debug.txt",
   $"{DateTime.Now} ENTER SCREWING COMPLETE\r\n");

            File.AppendAllText("debug.txt",
$"{DateTime.Now} CurrentActivity={CurrentActivity}\r\n");


            File.AppendAllText("debug.txt",
$"{DateTime.Now} SentInJems={ListOfActivities[CurrentActivity].SentInJems}\r\n");


            // FIX #7: Usunięto "|| true" – teraz SentInJems jest faktycznie sprawdzane
            if (!ListOfActivities[CurrentActivity].SentInJems)
            {
                for (int i = 0; i < ScrewsList.Count; i++)
                {
                    api.AddMeasurementsToBody(MainWindow.Barcode, i, ScrewsList[i].ActivityName);
                }

                if (WipStartResult == false)
                {
                    // HTTP – OK, jesteśmy już na wątku tła (Task.Run z CheckJobCompleted)
                    api.StartWip(MainWindow.Barcode, $"{ListOfActivities[CurrentActivity].Name}");
                }

                api.AddMesurements();
                api.CompleteWip();
                WipStartResult = false;

                // FIX #9: measurements2 jako statyczne pole – czyść synchronicznie,
                // nie przypisuj nowego obiektu jeśli inne wątki mogą go trzymać
                lock (JemsEndpointsMethods.measurements2Lock) // dodaj ten lock w JemsEndpointsMethods
                {
                    JemsEndpointsMethods.measurements2.Clear();
                    JemsEndpointsMethods.measurements2 = new JArray();
                }

                if (ListOfActivities[CurrentActivity].MessageDisplay == true)
                {
                    // FIX #4: MessageBox z wątku tła przez Dispatcher
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show(
                            "Zrób AOI i naciśnij OK.",
                            "Informacja",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information,
                            MessageBoxResult.OK,
                            MessageBoxOptions.DefaultDesktopOnly);
                    });
                }
            }

            CurrentActivity++;

            if (ListOfActivities.Count > CurrentActivity)
            {
                // FIX #7: Usunięto "|| true"
                if (!ListOfActivities[CurrentActivity].SentInJems)
                {
                    // HTTP na wątku tła – OK
                    var res = api.StartWip(MainWindow.Barcode, $"{ListOfActivities[CurrentActivity].Name}");
                    if (!res)
                    {
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                            MessageBox.Show(
                                "Błąd Wip Start!!!!",
                                "Błąd",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error,
                                MessageBoxResult.OK,
                                MessageBoxOptions.DefaultDesktopOnly));
                    }
                }

                NumberOfScrews = ListOfActivities[CurrentActivity].CountOfScrews;

                ScrewsList.Clear();
                for (int i = 0; i < NumberOfScrews; i++)
                {
                    ScrewsList.Add(new Tightening());
                }

                // Aktualizacje UI przez Dispatcher
                Dispatcher.Invoke(() => labelStatusInfo.Content = $"{ListOfActivities[CurrentActivity].Name}\nWkręć śruby!");

                StartSetLabels();
            }
            else // wkręcanie zakończone
            {
                if (CheckTackTime)
                    Save.SaveQC2(Barcode);

                if (modbusClient.Connected)
                    modbusClient.WriteSingleRegister(4001, 1);

                CurrentActivity = 0;
                NumberOfScrews = ListOfActivities[CurrentActivity].CountOfScrews;
                WipStarted = false;
                StartSetLabels();

                Dispatcher.Invoke(() =>
                {
                    labelStatusInfo.Content = "Wkręcanie zakończone pomyślnie\nZeskanuj kolejny produkt!";
                    labelStatusInfo.Background = System.Windows.Media.Brushes.LawnGreen;
                });

                if (_autoHotKey && GetActivities.IfTrueSendBarcodeToAplication2)
                {
                    try
                    {
                        SendKeyboard.GetFocusToApp2AndSendBarcode();
                    }
                    catch (Exception)
                    {
                        // ignoruj – brak focus to nie crash
                    }
                }

                _previousBarcode = Barcode;
                Barcode = "";

                Dispatcher.Invoke(() =>
                {
                    textBoxBarcode.IsEnabled = true;
                    textBoxBarcode.Text = string.Empty;
                });
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e) // przy zamykaniu aplikacji 
        {
            try
            {
                if (modbusClient.Connected) //jeśli komunikacja modbus jest nawiązana
                    modbusClient.Disconnect(); // to ją zamykamy

                if (modbusClientDPC.Connected) //jeśli komunikacja modbus jest nawiązana
                    modbusClientDPC.Disconnect(); // to ją zamykamy

                if (Barcode.Length > 5 && WipStarted)
                {
                    var api = new JemsEndpointsMethods();
                    if (JemsEndpointsMethods.measurements2.Count > 1)
                    {
                        api.AddMesurements();
                        JemsEndpointsMethods.measurements2.Clear();
                        JemsEndpointsMethods.measurements2 = new JArray();
                        ScrewsListToJEMS.Clear();
                    }
                   // api.AbortWip();
                }
            }
            catch (Exception)
            {

                ;
            }

        }

        private void button_Click(object sender, RoutedEventArgs e) // przycisk reset
        {

            if(Barcode.Length > 5 && WipStarted)
            {
                var api = new JemsEndpointsMethods();
                if (JemsEndpointsMethods.measurements2.Count > 1)
                {
                    api.AddMesurements();
                    JemsEndpointsMethods.measurements2.Clear();
                    JemsEndpointsMethods.measurements2 = new JArray();
                    ScrewsListToJEMS.Clear();
                }
              //  api.AbortWip();
            }

            ScrewsList.Clear();
            for (int i = 0; i < NumberOfScrews; i++)
            {
                ScrewsList.Add(new Tightening());
            }
            _previousBarcode = Barcode; // zapisywanie do historii, jesli kolejny raz zeskanujesz ten sam numer to śruby które są już wkręcone nie mają limitu wkręcania
            Barcode = String.Empty; // czyszczenie barkodu

            Dispatcher.Invoke(new Action(() => labelStatusInfo.Content = "Podaj barkod!"));
            Dispatcher.Invoke(new Action(() => labelStatusInfo.Background = System.Windows.Media.Brushes.LightSteelBlue));
            Dispatcher.Invoke(new Action(() => textBoxBarcode.Text = String.Empty));
            Dispatcher.Invoke(new Action(() => textBoxBarcode.IsEnabled = true));
            CurrentActivity = 0;

            if (ListOfActivities != null && ListOfActivities.Count > 0)
            {
                NumberOfScrews = ListOfActivities[CurrentActivity].CountOfScrews;
                StartSetLabels();
            }

            try
            {
                if (modbusClient.Connected)
                    modbusClient.Disconnect(); //restart komunikacji modbus
                if (modbusClientDPC.Connected)
                    modbusClientDPC.Disconnect(); //restart komunikacji modbus
                Thread.Sleep(250);

                modbusClient.Connect();
                modbusClientDPC.Connect();
                modbusClient.WriteSingleRegister(4001, 1); // zablokowanie wkrętaka
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd podczas nawiązywania połączenia ModbusTCP: " + ex, "Błąd ModbusTcp", MessageBoxButton.OK, MessageBoxImage.Exclamation, MessageBoxResult.OK, MessageBoxOptions.DefaultDesktopOnly);
            }

        }

        private void labelScrew_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) // po wciśnięciu na kontorlkę która wskazuje na wkręcenie wyświetlane jest nowe okno z listą parametrów
        {

            System.Windows.Controls.Label label = (System.Windows.Controls.Label)sender;

            if (label.Background == Brushes.LawnGreen)
            {
                var labelNumber = label.Name.Substring(10);

                int indexOfListToDisplay = 0;

                bool success = int.TryParse(labelNumber, out indexOfListToDisplay);

                if (success && indexOfListToDisplay > 0)
                {
                    ViewElementOfList win2 = new ViewElementOfList(indexOfListToDisplay - 1);
                    win2.Show();
                }


            }

        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (System.Environment.MachineName.Equals("PLKWIM0T21B4S06"))
            {
                this.WindowState = WindowState.Maximized;
                // window.WindowState = WindowState.Maximized;
            }
            else
            {
                var desktopWorkingArea = System.Windows.SystemParameters.WorkArea;
                this.Left = desktopWorkingArea.Right - this.Width - 500;
                this.Top = desktopWorkingArea.Bottom - this.Height * 1.1;
            }


        }

        private void Download_Click(object sender, RoutedEventArgs e)
        {
            // załadowanie nastaw z pliku JSON jako lista obiektów, każdy obiekt odpowiada jednej aktywności
            var activityDataList = DownloadJsonFile.OpenJsonFile();

            // weryfikacja czy lista została utworzona i czy są w niej obiekty
            if (activityDataList != null)
            {
                // Przykładowe dane do testów
                string computerName = "PLKWIM0T21B4S01";
                string productName = "Q13262EUC00-CHS";

                // Przykład użycia metody do odczytania modelu dla danego komputera i stanowiska, model ładowany jest tylko raz więc musi być taki sam dla wszystkich aktywności
                // dlatego szukany jest tylko pierwsza zgodna z wytycznymi aktywność
                int? model = DownloadJsonFile.FindModelByComputerAndProductName(activityDataList, computerName, productName);

                if (model.HasValue)
                {
                    ModelSelection = model.Value;
                }
                else
                {
                    MessageBox.Show($"Nie ustawiono właściwego modelu ponieważ nie znaleziono nastaw dla produktu: {productName}  i komputera: {computerName}");
                }

                // przykład użycia metody do aktualizacji listy aktywności do wykonania dla danego stanowiska i produktu
                DownloadJsonFile.FindAndAddActivities(activityDataList, computerName, productName);

                // Wyświetlanie dodanych aktywności
                foreach (var activity in MainWindow.ListOfActivities)
                {
                    MessageBox.Show($"Name: {activity.Name}, CountOfScrews: {activity.CountOfScrews}, AngleMin: {activity.AnleMin}, Preset: {activity.Preset}");
                }

                // przykład użycia metody do aktualizacji ilustracji do wyświetlenia
                string? image = DownloadJsonFile.FindImageNameByComputerAndProductName(activityDataList, computerName, productName);

                if (!string.IsNullOrEmpty(image))
                {
                    MessageBox.Show($"Nazwa pliku dla ilustracji to: {image}");
                }
                else
                {
                    MessageBox.Show($"Nie ustawiono właściwej ilustracji ponieważ nie znaleziono nastaw dla produktu: {productName}  i komputera: {computerName}");
                }

            }

        }

        private void token_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(jemsApiToken);
        }

        private async void Log_Click(object sender, RoutedEventArgs e)
        {

            containerList.Add(new DataContainer("123456", 7, "HMI"));

            if (zapis == null || !zapis.IsAlive)
            {
                zapis = new Thread(() => Save.SaveLogAsync());
                zapis.Start();
            }
            MessageBox.Show("komunikat po wywołaniu");

        }

        private void button1_Click(object sender, RoutedEventArgs e)
        {
            var api = new JemsEndpointsMethods();
            api.StartWip(MainWindow.Barcode, $"{ListOfActivities[CurrentActivity].Name}"); // startuje Wip

        }

        private void button2_Click(object sender, RoutedEventArgs e)
        {
            int[] presetData = MainWindow.modbusClient.ReadHoldingRegisters(1, 15);


            string debug2 = $"=== RAPORT PO ZDARZENIU ===\n" +
               $" presetData{presetData[0]}\n" +    // Event count no. 
               $"Torque{presetData[1]}\n" +            // Fastening time (ms) 
               $"TorqueMin{presetData[2]}\n" +         // Preset no. 
               $"TargetAngle: {presetData[3]}\n" +                // Target torque 
               $"MinAngle: {presetData[4]}\n" +                // Converted torque 
               $"MaxAngle: {presetData[5]} rpm\n" +          // Target speed (rpm) 
               $"SnugTorue: {presetData[6]}°\n" +                         // A1 (degree) 
               $"Speed: {presetData[7]}°\n" +                         // A2 (degree) 
               $"FreeFasteningAngle: {presetData[8]}°\n" +                         // A3 (degree) 
               $"FreeFasteningSpeed: {presetData[9]}\n" +         // Screw count value 
               $"SoftStart: {presetData[10]}\n" +                      // Error 
               $"SeatingPoint: {presetData[11]}\n" +     // Forward / Loosening 
               $"TorqueRisingRate: {presetData[12]}\n" +     // Status 
               $"RampUpSpeed: {presetData[13]}°\n";       // Snug torque angle 

            MessageBox.Show(debug2);

            MainWindow.modbusClient.WriteSingleRegister(4001,0);
            int[] monitoringData = MainWindow.modbusClient.ReadInputRegisters(3200, 14);

            string debug = $"=== RAPORT PO ZDARZENIU ===\n" +
                           $"[3200] Licznik cykli (Event Count): {monitoringData[0]}\n" +    // Event count no. 
                           $"[3201] Czas dokręcania: {monitoringData[1]} ms\n" +            // Fastening time (ms) 
                           $"[3202] Numer programu (Preset): {monitoringData[2]}\n" +         // Preset no. 
                           $"[3203] Moment docelowy: {monitoringData[3]}\n" +                // Target torque 
                           $"[3204] Moment uzyskany: {monitoringData[4]}\n" +                // Converted torque 
                           $"[3205] Prędkość docelowa: {monitoringData[5]} rpm\n" +          // Target speed (rpm) 
                           $"[3206] Kąt A1: {monitoringData[6]}°\n" +                         // A1 (degree) 
                           $"[3207] Kąt A2: {monitoringData[7]}°\n" +                         // A2 (degree) 
                           $"[3208] Kąt A3: {monitoringData[8]}°\n" +                         // A3 (degree) 
                           $"[3209] Licznik śrub sterownika: {monitoringData[9]}\n" +         // Screw count value 
                           $"[3210] Kod błędu: {monitoringData[10]}\n" +                      // Error 
                           $"[3211] Kierunek (0=Prawo, 1=Lewo): {monitoringData[11]}\n" +     // Forward / Loosening 
                           $"[3212] Status operacji sterownika: {monitoringData[12]}\n" +     // Status 
                           $"[3213] Kąt punktu dociągnięcia: {monitoringData[13]}°\n";       // Snug torque angle 

            MessageBox.Show(debug);
        }
    }
}


//{
//    "wipId": 5102594,
//  "measurements": [
//    {
//        "measurementLabel": "A3",
//      "measurementData": "22",
//      "measurementUnitId": 1,
//      "measurementUnitName": "bonki",
//      "parametricFlag": true,
//      "failOnLimits": true,
//      "lowerLimit": "20",
//      "upperLimit": "25",
//      "measurementMessage": "Temperature within acceptable range",
//      "measureStatus": "Pass",
//      "expectedValue": "22"
//    },
//    {
//        "measurementLabel": "A2",
//      "measurementData": "1",
//      "measurementUnitId": 2,
//      "measurementUnitName": "Bar",
//      "parametricFlag": true,
//      "failOnLimits": true,
//      "lowerLimit": "1",
//      "upperLimit": "1",
//      "measurementMessage": "Pressure within acceptable range",
//      "measureStatus": "Pass",
//      "expectedValue": "1"
//    }
//  ]
//}