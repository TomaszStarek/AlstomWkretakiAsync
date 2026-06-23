using EasyModbus;
using EvBoxScrewdrivers.JEMS;
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace EvBoxScrewdrivers
{
    public static class GetActivities
    {
        public static string LastProductNumber { get; set; } = "";
        public static bool IfTrueSendBarcodeToAplication2 = true;

        private static void SelectModel(string productNumber) // w zależności od modelu i nazwy komputera wybierny jest odpowiedni model
        {
          
            switch (System.Environment.MachineName)
            {
                case "PLKWIM0T21B4S01":
                    if (productNumber.ToUpper()[0] == 'L')
                    {
                        if (productNumber.ToUpper().Equals("L24871NAB0M-MB0") ||

                            productNumber.ToUpper().Equals("L24871NAC0M-MB0") ||

                            productNumber.ToUpper().Equals("L33262EUC0M-MB0") ||
                            productNumber.ToUpper().Equals("L33262EUC0M-MBS")
                            )
                        {
                            MainWindow.ModelSelection = 3;
                        }
                        else
                            MainWindow.ModelSelection = 2;
                    }
                    // dopisano dnia 25.04.2024 dla Q332SSFRC1E-CHS
                    else if (productNumber.ToUpper().Equals("Q332SSFRC1E-CHS"))
                    {
                        MainWindow.ModelSelection = 4;
                    }
                    //
                    else
                        MainWindow.ModelSelection = 1;
                    break;

                case "PLKWIM0T21B4S06":
                    MainWindow.ModelSelection = 1;
                    break;

                case "PLKWIM0T21B4S03":
                    if (productNumber.ToUpper().Equals("Q332S2DEC00-CHS") ||  //socket bez licznika
                       productNumber.ToUpper().Equals("Q332S2EUC00-CHS")
                       )
                    {
                        MainWindow.ModelSelection = 1;
                    }
                    else if (productNumber.ToUpper().Equals("Q332S2DEC8M-MBS") ||   //socket z licznikiem
                            productNumber.ToUpper().Equals("Q332S2EUC80-CHS") ||
                            productNumber.ToUpper().Equals("Q332S2DEC80-CHS") ||
                            productNumber.ToUpper().Equals("Q316S2EUC80-CHS")
                        )
                    {
                        MainWindow.ModelSelection = 2;
                    }
                    else if (productNumber.ToUpper().Equals("Q33262EUC80-CHS"))     //cable z bezpiecznikiem
                    {
                        MainWindow.ModelSelection = 4;
                    }
                    else if (productNumber.ToUpper().Equals("Q332SSFRC10-CHS"))
                    {
                        MainWindow.ModelSelection = 5;
                    }
                    //dopisano dnia 26.04.2024
                    else if (productNumber.ToUpper().Equals("Q332SSFRC1E-CHS"))
                    {
                        MainWindow.ModelSelection = 6;
                    }
                    //
                    else                                                            //cable
                    {
                        MainWindow.ModelSelection = 3;
                    }

                    break;

                case "PLKWIM0T21B4S04":
                    if (productNumber.ToUpper().Equals("L13262EUC00-CH0") ||
                        productNumber.ToUpper().Equals("L13262EUC00-CHS") ||
                        productNumber.ToUpper().Equals("L31662EUC00-CH0") ||
                        productNumber.ToUpper().Equals("L31662EUC00-CHS") ||
                        productNumber.ToUpper().Equals("L33262EUC00-CH0") ||
                        productNumber.ToUpper().Equals("L33262EUC00-CHS") ||
                        productNumber.ToUpper().Equals("L33262EUC0M-MB0") ||
                        productNumber.ToUpper().Equals("L24871NAB0M-MB0") ||
                        productNumber.ToUpper().Equals("L33262APC0M-MB0") || //zmiana na 13.05.2024
                        productNumber.ToUpper().Equals("L33262EUC0M-MBS") ||
                        productNumber.ToUpper().Equals("L13262EUC0S-CHS") ||
                        productNumber.ToUpper().Equals("L31662EUC0S-CH0") ||
                        productNumber.ToUpper().Equals("L31662EUC0S-CHS") ||
                        productNumber.ToUpper().Equals("L33262EUC0S-CH0") ||
                        productNumber.ToUpper().Equals("L33262EUC0S-CHS")
                       )
                    {
                        MainWindow.ModelSelection = 5;    //cable
                    }
                    else if (productNumber.ToUpper()[0] == 'L')
                    {
                        MainWindow.ModelSelection = 6;  //socket
                    }
                    else if (productNumber.ToUpper().Equals("Q33262EUC8M-MBS"))
                    {
                        MainWindow.ModelSelection = 1;
                    }
                    else if (productNumber.ToUpper().Equals("Q33262EUC80-CHS"))
                    {
                        MainWindow.ModelSelection = 2;
                    }
                    else if (productNumber.ToUpper().Equals("Q332SSFRC10-CHS") ||
                                productNumber.ToUpper().Equals("Q332SSFRC1E-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2EUC80-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2EUC00-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2DEC8M-MBS") ||
                                productNumber.ToUpper().Equals("Q332S2DEC00-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2DEC80-CHS") ||
                                productNumber.ToUpper().Equals("Q316S2EUC80-CHS")
                        )
                    {
                        MainWindow.ModelSelection = 3;
                    }
                    else  //Q31662EUC00-CHS Q33262EUC00-CHS
                    {
                        MainWindow.ModelSelection = 4;
                    }
                    break;

                case "PLKWIM0T26B2PR2":      // stanowisko60
                    if (productNumber.ToUpper().Equals("Q31662EUC00-CHS") ||  // wersje socket
                        productNumber.ToUpper().Equals("Q33262EUC00-CHS") ||
                        productNumber.ToUpper().Equals("Q33262EUC8M-MBS") ||
                        productNumber.ToUpper().Equals("Q33262EUC80-CHS") ||
                        productNumber.ToUpper().Equals("Q332SSFRC10-CHS") || //dopisane 25.04.2024
                        productNumber.ToUpper().Equals("Q332SSFRC1E-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2EUC80-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2EUC00-CHS") ||
                        productNumber.ToUpper().Equals("Q316S2EUC80-CHS")
                        )
                    {
                        MainWindow.ModelSelection = 1;
                    }
                    else //Q332S2DEC8M-MBS  Q332S2DEC00-CHS  Q332S2DEC80-CHS
                    {
                        MainWindow.ModelSelection = 2;
                    }
                    break;
                //
                case "PLKWIM0T21B4S02":      // stanowisko20

                    if (productNumber.ToUpper().Equals("Q33262EUC8M-MBS") ||
                        productNumber.ToUpper().Equals("Q33262EUC80-CHS") ||
                        productNumber.ToUpper().Equals("Q332SSFRC10-CHS") ||
                        productNumber.ToUpper().Equals("Q332SSFRC1E-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2EUC80-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2DEC80M-MBS") ||
                        productNumber.ToUpper().Equals("Q316S2EUC80-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2DEC80-CHS")
                            )
                    {
                        MainWindow.ModelSelection = 2;
                    }
                    else
                        MainWindow.ModelSelection = 1;
                    break;
                // 

                case "PLKWIM0T21B4S05":

                    if (productNumber.ToUpper().Equals("L13262EUC00-CH0") ||
                        productNumber.ToUpper().Equals("L13262EUC00-CHS") ||
                        productNumber.ToUpper().Equals("L31662EUC00-CH0") ||
                        productNumber.ToUpper().Equals("L31662EUC00-CHS") ||
                        productNumber.ToUpper().Equals("L33262EUC00-CH0") ||
                        productNumber.ToUpper().Equals("L33262EUC00-CHS") ||
                        productNumber.ToUpper().Equals("L33262EUC0M-MB0") ||
                        productNumber.ToUpper().Equals("L24871NAB0M-MB0") ||
                        productNumber.ToUpper().Equals("L33262APC0M-MB0") || //zmiana na 13.05.2024
                        productNumber.ToUpper().Equals("L33262EUC0M-MBS") ||
                        productNumber.ToUpper().Equals("L13262EUC0S-CHS") ||
                        productNumber.ToUpper().Equals("L31662EUC0S-CH0") ||
                        productNumber.ToUpper().Equals("L31662EUC0S-CHS") ||
                        productNumber.ToUpper().Equals("L33262EUC0S-CH0") ||
                        productNumber.ToUpper().Equals("L33262EUC0S-CHS")
                    )
                    {
                        MainWindow.ModelSelection = 3;
                    }
                    else if (productNumber.ToUpper().Equals("L332S2EUC00-CH0") ||
                        productNumber.ToUpper().Equals("L332SSEUC00-CH0") ||
                        productNumber.ToUpper().Equals("L332SSEUC00-CHS") ||
                        productNumber.ToUpper().Equals("L332SSEUC0M-MB0") ||
                        productNumber.ToUpper().Equals("L332S2EUC00-CHS") ||
                        productNumber.ToUpper().Equals("L332S2EUC0S-CHS") ||
                        productNumber.ToUpper().Equals("L332SSEUC0S-CHS")


                    )
                    {
                        MainWindow.ModelSelection = 4;
                    }
                    else if (productNumber.ToUpper().Equals("Q31662EUC00-CHS") ||
                            productNumber.ToUpper().Equals("Q33262EUC00-CHS") ||      //Q332S2DEC8M-MBS
                                productNumber.ToUpper().Equals("Q332S2DEC00-CHS") ||
                                productNumber.ToUpper().Equals("Q13262EUC00-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2EUC00-CHS")
                        )
                    {
                        MainWindow.ModelSelection = 2;
                    }
                    else
                        MainWindow.ModelSelection = 1;
                    break;

                // dopisane nowe stanowisko w dniu 27.05.2024
                case "PLKWIM0T21EVB02":      // stanowisko SOCKET

                    if (productNumber.ToUpper().Equals("Q332SSFRC10-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2EUC80-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2EUC00-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2DEC80M-MBS") ||
                        productNumber.ToUpper().Equals("Q332S2DEC00-CHS") ||
                        productNumber.ToUpper().Equals("Q316S2EUC80-CHS") ||
                        productNumber.ToUpper().Equals("Q332S2DEC80-CHS") ||
                        productNumber.ToUpper().Equals("L332S2EUC00-CH0") ||
                        productNumber.ToUpper().Equals("L332SSEUC00-CH0") ||
                        productNumber.ToUpper().Equals("L332SSEUC0M-MB0") ||
                        productNumber.ToUpper().Equals("L332S2EUC00-CHS") ||
                        productNumber.ToUpper().Equals("L332S2EUC0S-CHS") ||
                        productNumber.ToUpper().Equals("L332SSEUC0S-CHS")
                        )
                    {
                        MainWindow.ModelSelection = 4;
                    }
                    else if (productNumber.ToUpper().Equals("Q13262EUC00-CHS") ||
                        productNumber.ToUpper().Equals("Q31662EUC00-CHS") ||
                        productNumber.ToUpper().Equals("Q33262EUC00-CHS") ||
                        productNumber.ToUpper().Equals("Q33262EUC8M-MBS") ||
                        productNumber.ToUpper().Equals("Q33262EUC80-CHS")
                        )
                    {
                        MainWindow.ModelSelection = 3;
                    }
                    else
                        MainWindow.ModelSelection = 1;
                    break;

                default:
                    if (productNumber.ToUpper().Equals("L13262EUC00-CH0") ||
                         productNumber.ToUpper().Equals("L13262EUC00-CHS") ||
                         productNumber.ToUpper().Equals("L31662EUC00-CH0") ||
                         productNumber.ToUpper().Equals("L31662EUC00-CHS") ||
                         productNumber.ToUpper().Equals("L33262EUC00-CH0") ||
                         productNumber.ToUpper().Equals("L33262EUC00-CHS") ||
                         productNumber.ToUpper().Equals("L33262EUC0M-MB0") ||
                         productNumber.ToUpper().Equals("L24871NAB0M-MB0") ||
                         productNumber.ToUpper().Equals("L33262APC0M-MB0") || //zmiana na 13.05.2024
                         productNumber.ToUpper().Equals("L33262EUC0M-MBS") ||
                         productNumber.ToUpper().Equals("L13262EUC0S-CHS") ||
                         productNumber.ToUpper().Equals("L31662EUC0S-CH0") ||
                         productNumber.ToUpper().Equals("L31662EUC0S-CHS") ||
                         productNumber.ToUpper().Equals("L33262EUC0S-CH0") ||
                         productNumber.ToUpper().Equals("L33262EUC0S-CHS")
                        )
                    {
                        MainWindow.ModelSelection = 5;    //cable
                    }
                    else if (productNumber.ToUpper()[0] == 'L')
                    {
                        MainWindow.ModelSelection = 6;  //socket
                    }
                    else if (productNumber.ToUpper().Equals("Q33262EUC8M-MBS"))
                    {
                        MainWindow.ModelSelection = 1;
                    }
                    else if (productNumber.ToUpper().Equals("Q33262EUC80-CHS"))
                    {
                        MainWindow.ModelSelection = 2;
                    }
                    else if (productNumber.ToUpper().Equals("Q332SSFRC10-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2EUC80-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2EUC00-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2DEC8M-MBS") ||
                                productNumber.ToUpper().Equals("Q332S2DEC00-CHS") ||
                                productNumber.ToUpper().Equals("Q332S2DEC80-CHS") ||
                                productNumber.ToUpper().Equals("Q316S2EUC80-CHS")
                        )
                    {
                        MainWindow.ModelSelection = 3;
                    }
                    else  //Q31662EUC00-CHS Q33262EUC00-CHS
                    {
                        MainWindow.ModelSelection = 4;
                    }
                    break;
            }
        }
        private static void ChooseChargerImage(string productNumber, System.Windows.Controls.Image image)
        {
            var nameOfImage = "";

            if (productNumber.Equals("Q332SSFRC10-CHS") ||
               productNumber.Equals("Q332S2EUC80-CHS") ||
               productNumber.Equals("Q332S2EUC00-CHS") ||
               productNumber.Equals("Q332S2DEC8M-MBS") ||
               productNumber.Equals("Q332S2DEC00-CHS") ||
               productNumber.Equals("Q316S2EUC80-CHS") ||
               productNumber.Equals("Q332S2DEC80-CHS"))
            {
                nameOfImage = "LIVIQO SOCKET.png";
            }
            else if (productNumber.Equals("Q13262EUC00-CHS") ||
               productNumber.Equals("Q31662EUC00-CHS") ||
               productNumber.Equals("Q33262EUC00-CHS") ||
               productNumber.Equals("Q33262EUC8M-MBS") ||
               productNumber.Equals("Q33262EUC80-CHS"))
            {
                nameOfImage = "LIVIQO CABLE.png";
            }
            else if (productNumber.Equals("L332S2EUC00-CH0") ||
                productNumber.Equals("L332SSEUC00-CH0") ||
                productNumber.Equals("L332SSEUC00-CHS") ||
                productNumber.Equals("L332SSEUC0M-MB0") ||
                productNumber.Equals("L332S2EUC00-CHS") ||
                productNumber.Equals("L332S2EUC0S-CHS") ||
                productNumber.Equals("L33262APC0M-MB0") || //zmiana na 13.05.2024
                productNumber.Equals("L332SSEUC0S-CHS"))
            {
                nameOfImage = "LIVO SOCKET EU.png";
            }
            else if (productNumber.Equals("L13262EUC00-CH0") ||
                productNumber.Equals("L13262EUC00-CHS") ||
                productNumber.Equals("L31662EUC00-CH0") ||
                productNumber.Equals("L31662EUC00-CHS") ||
                productNumber.Equals("L33262EUC00-CH0") ||
                productNumber.Equals("L33262EUC00-CHS") ||
                productNumber.Equals("L33262EUC0M-MB0") ||
                productNumber.Equals("L33262EUC0M-MBS") ||
                productNumber.Equals("L13262EUC0S-CHS") ||
                productNumber.Equals("L31662EUC0S-CH0") ||
                productNumber.Equals("L31662EUC0S-CHS") ||
                productNumber.Equals("L33262EUC0S-CH0") ||
                productNumber.Equals("L33262EUC0S-CHS")

                )
            {
                nameOfImage = "LIVO CABLE EU.png";
            }
            else if (productNumber.Equals("L332SSEUC0M-MB0"))
            {
                nameOfImage = "LIVO SOCKET MERCEDES (UL, US).png";
            }
            else if (productNumber.Equals("L24871NAB0M-MB0") ||
                productNumber.Equals("L33262APC0M-MB0") || //zmiana na 13.05.2024
                productNumber.Equals("L24871NAC0M-MB0") ||
                productNumber.Equals("L33262APC0M-MB0") ||
                productNumber.Equals("L33262EUC0M-MB0") ||
                productNumber.Equals("L33262EUC0M-MBS")
                )
            {
                nameOfImage = "LIVO CABLE MERCEDES (US, UL).png";
            }
            else
                nameOfImage = "LIVIQO CABLE.png";

            try
            {
                Application.Current.Dispatcher.BeginInvoke(
                    DispatcherPriority.Background,
                    new Action(() => {
                        image.Source = new BitmapImage(new Uri(AppDomain.CurrentDomain.BaseDirectory
                        + nameOfImage, UriKind.Absolute));
                    }));
            }
            catch (Exception)
            {
                ;
            }

        }
        public static bool GetBoardDataAndChooseActivitiesToDoThenReturnIsNeedToChangeModel(string serialNumber, System.Windows.Controls.Image image, Label label, TextBox textbox)
        {
            string? productNumber = "";
            string? productWipId = "";

            try
            {
                // Tu zostało zmienione na odczyt z JEMS

                productNumber = JemsEndpointsMethods.MaterialName; // materialName i Id są zapisywane przy wywołaniu funkcji api.WipId(Barcode) 256 linia MainWindow.xaml.cs
                productWipId = JemsEndpointsMethods.Id.ToString();
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MainWindow mainWindow = (MainWindow)Application.Current.MainWindow;
                    mainWindow.labelProductNumber.Content = productNumber;
                });

                //var productNumber = CheckHistoryMes.GetBoardData(serialNumber, "evbox");
                // poniżej można wpisać wartość bezpośrednio w celu wykonania testów, zakomentować po testach
                // productNumber = "L33262APC0M-MB0"; 
                if (productNumber.StartsWith("C-"))
                {
                    productNumber = productNumber.Substring(2);
                }

                if (productNumber.ToUpper().Equals(LastProductNumber.ToUpper()))
                    return false;
                else
                    LastProductNumber = productNumber;
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.Message);
                return false;
            }
 



            try
            {
                var activityDataList = DownloadJsonFile.OpenJsonFile();
                if (activityDataList != null)
                {
                    var computerName = System.Environment.MachineName;
                    // computerName = "PLKWIM0P16B2WK1";
                    computerName = "PLKWIM0P17B4WK1"; 
                    MainWindow.ModelSelection = DownloadJsonFile.FindModelByComputerAndProductName(activityDataList, computerName, productNumber);
                    string? imagePath = DownloadJsonFile.FindImageNameByComputerAndProductName(activityDataList, computerName, productNumber);
                    DownloadJsonFile.FindAndAddActivities(activityDataList, computerName, productNumber);

                    var tesr = MainWindow.ListOfActivities;

                    if(imagePath != null)
                    {
                        try
                        {
                            Application.Current.Dispatcher.BeginInvoke(
                                DispatcherPriority.Background,
                                new Action(() =>
                                {
                                    image.Source = new BitmapImage(new Uri(AppDomain.CurrentDomain.BaseDirectory
                                    + imagePath, UriKind.Absolute));
                                }));
                        }
                        catch (Exception)
                        {
                            return false;
                        }
                    }

                    return true;
                }
                else
                {
                    MessageBox.Show("Błąd pliku konfiguracyjnego");
                }
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.Message);
            }
            return false;
        }

    }
}
