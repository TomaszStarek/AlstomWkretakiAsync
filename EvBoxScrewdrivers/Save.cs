using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;


namespace EvBoxScrewdrivers
{
    public class Save
    {

        public static bool trwaZapis = false;
        public static List<DataContainer> containerList = new List<DataContainer>();

        public static void SaveLog(string serial, int listIndex, string NameOfStep)
        {
            var index = listIndex + 1;
            string indexString = index.ToString();
            if (index <= 9)
                indexString = "0" + indexString;
            try
            {
                string sciezka = @"\\AWECN1KWIPAR40\\parser\\Generic file\";
                DateTime stop = DateTime.Now;
                if (!Directory.Exists(sciezka))
                {
                    System.IO.Directory.CreateDirectory(sciezka);
                }
                if (serial != null)
                    serial = Regex.Replace(serial, @"\s+", string.Empty);

                string fileName = $"{serial}_{index}-({stop.Day}-{stop.Month}-{stop.Year} {stop.Hour}-{stop.Minute}-{stop.Second}).Tars";
                string fullPath = Path.Combine(sciezka, fileName);

                //bool fileExists = Directory.GetFiles(Path.Combine(sciezka, "Testowy"), $"*{serial}*").Length > 0;
                bool fileExists = Directory.GetFiles(Path.Combine(sciezka), $"*{serial}*").Length > 0;
                int attempt = 1;

                //pętla dodana w celu opóźnienia zapisu pliku jeśli poprzedni nie został zaciągnięty do JEMS
                while (fileExists && attempt <= 4)
                {
                    
                    if (attempt <=3)
                    {
                       // MessageBox.Show("Oczekiwanie na odczyt logów przez JEMS");
                    }
                    else if (attempt == 4)
                    {
                        MessageBox.Show("Błąd odczytu logów przez JEMS. \nOdczekaj chwilę i potwierdź. \nSprawdź czy krok został poprawnie zarejestrowany w MES");
                        return;
                    }

                    System.Threading.Thread.Sleep(1000); // Oczekiwanie 1 sekund przed ponownym sprawdzeniem
                    fileExists = Directory.GetFiles(Path.Combine(sciezka), $"*{serial}*").Length > 0;
                    attempt++;
                }

                using (StreamWriter sw = new StreamWriter(fullPath))
                {
                    sw.WriteLine($"S{serial}");
                    sw.WriteLine("CEVBOX");
                    sw.WriteLine($"N{System.Environment.MachineName}_{NameOfStep.Substring(NameOfStep.Length - 2)}_s{indexString}");
                    sw.WriteLine($"P{NameOfStep}_s{indexString}");
                    sw.WriteLine("Ooperator");
                    if (MainWindow.ScrewsList[listIndex].Status == 1)
                        sw.WriteLine("TP");
                    sw.WriteLine("MTargetTorque");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TargetTorque}");
                    sw.WriteLine("MConvertedTorque");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].ConvertedTorque}");
                    sw.WriteLine("MTargetSpeed");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TargetSpeed}");
                    sw.WriteLine("MA1");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].A1}");
                    sw.WriteLine("MA2");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].A2}");
                    sw.WriteLine("MA3");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].A3}");
                    sw.WriteLine("MTorqueLimitInPercent");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TorqueMin}");
                    sw.WriteLine("[" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                    sw.WriteLine("]" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                }

                SaveCopyLog(serial, listIndex, NameOfStep);
            }
            catch (IOException iox)
            {
                MessageBox.Show(iox.Message);
            }
        }
        

        public static void SaveCopyLog(string serial, int listIndex, string NameOfStep)
        {
            var index = listIndex + 1;
            string indexString = index.ToString();
            if (index <= 9)
                indexString = "0" + indexString;
            try
            {
                DateTime stop = DateTime.Now;
                // zmienić na prawidłową dla JDOC
                string sciezka = @"C:/copylogi/" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @"/";      //definiowanieścieżki do której zapisywane są logi
                
                if (Directory.Exists(sciezka))       //sprawdzanie czy sciezka istnieje
                {
                    ;
                }
                else
                    System.IO.Directory.CreateDirectory(sciezka); //jeśli nie to ją tworzy

                if (serial != null)
                    serial = Regex.Replace(serial, @"\s+", string.Empty);

                using (StreamWriter sw = new StreamWriter(sciezka + serial + "_" + $"{listIndex + 1}" + "-" + "(" + stop.Day + "-" + stop.Month + "-" + stop.Year + " " + stop.Hour + "-" + stop.Minute + "-" + stop.Second + ")" + ".Tars"))
                {

                    sw.WriteLine($"S{serial}");
                    sw.WriteLine("CALSTOM");
                    sw.WriteLine($"N{System.Environment.MachineName}_{NameOfStep.Substring(NameOfStep.Length - 2)}_s{indexString}");
                    sw.WriteLine($"P{NameOfStep}_s{indexString}");
                    sw.WriteLine("Ooperator");
                    sw.WriteLine("TP");
                    sw.WriteLine("MEventCount");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].EventCount}");
                    sw.WriteLine("MFasteningTime");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].FasteningTime}");
                    sw.WriteLine("MPresetNumber");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].PresetNumber}");
                    sw.WriteLine("MTargetTorque");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TargetTorque}");
                    sw.WriteLine("MConvertedTorque");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].ConvertedTorque}");
                    sw.WriteLine("MTargetSpeed");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TargetSpeed}");
                    sw.WriteLine("MA1");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].A1}");
                    sw.WriteLine("MA2");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].A2}");
                    sw.WriteLine("MA3");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].A3}");
                    sw.WriteLine("MScrewCountValue");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].ScrewCountValue}");
                    sw.WriteLine("MError");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].Error}");
                    sw.WriteLine("MForwardOrLoosenig");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].ForwardOrLoosenig}");
                    sw.WriteLine("MStatus");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].Status}");
                    sw.WriteLine("MSnugTorqueAngle");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].SnugTorqueAngle}");
                    sw.WriteLine("MTCAMorACTM");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TCAMorACTM}");
                    sw.WriteLine("MTorque");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].Torque}");
                    sw.WriteLine("MTorqueLimitInPercent");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TorqueMin}");
                    sw.WriteLine("MTargetAngle");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TargetAngle}");
                    sw.WriteLine("MMinAngle");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].MinAngle}");
                    sw.WriteLine("MMaxAngle");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].MaxAngle}");
                    sw.WriteLine("MSnugTorue");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].SnugTorue}");
                    sw.WriteLine("MSpeed");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].Speed}");
                    sw.WriteLine("MFreeFasteningAngle");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].FreeFasteningAngle}");
                    sw.WriteLine("MFreeFasteningSpeed");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].FreeFasteningSpeed}");
                    sw.WriteLine("MSoftStart");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].SoftStart}");
                    sw.WriteLine("MSeatingPoint");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].SeatingPoint}");
                    sw.WriteLine("MTorqueRisingRate");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TorqueRisingRate}");
                    sw.WriteLine("MRampUpSpeed");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].RampUpSpeed}");
                    sw.WriteLine("MTorqueCompensation");
                    sw.WriteLine($"d{MainWindow.ScrewsList[listIndex].TorqueCompensation}");
                    sw.WriteLine("[" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                    sw.WriteLine("]" + stop.ToString("yyyy-MM-dd HH:mm:ss"));

                }

            }
            catch (IOException iox)
            {
                MessageBox.Show(iox.Message);
            }
        }

        public static void SaveGrn(string serial)
        {
            try
            {
                //zmienić na prawidłowy dla JDOC
                string sciezka = @"\\AWECN1KWIPAR40\\parser\\Generic file\";      //definiowanieścieżki do której zapisywane logi, zmienione na 13.05.2024
                DateTime stop = DateTime.Now.AddSeconds(1);
                if (Directory.Exists(sciezka))       //sprawdzanie czy sciezka istnieje
                {
                    ;
                }
                else
                    System.IO.Directory.CreateDirectory(sciezka); //jeśli nie to ją tworzy
                if (serial != null)
                    serial = Regex.Replace(serial, @"\s+", string.Empty);
                //zmienić na prawidłowy dla JDOC
               using (StreamWriter sw = new StreamWriter(@"\\AWECN1KWIPAR40\\parser\\Generic file\" + serial + "-" + "(" + stop.Day + "-" + stop.Month + "-" + stop.Year + " " + stop.Hour + "-" + stop.Minute + "-" + stop.Second + ")" + ".Tars")) // zmienione na 13.05.2024
                {

                    sw.WriteLine($"S{serial}");
                    sw.WriteLine("CEVBOX");
                    sw.WriteLine($"NEVBOX_DISPLAY_GRN");
                    sw.WriteLine($"PDISPLAY_GRN");
                    sw.WriteLine("Ooperator");
                    sw.WriteLine("TP");
                    sw.WriteLine("[" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                    sw.WriteLine("]" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                }
                
               
                string sourceFile = @"\\AWECN1KWIPAR40\\parser\\Generic file\" + serial + @"-" + @"(" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @" " + @stop.Hour + @"-" + @stop.Minute + @"-" + @stop.Second + @")" + @".Tars"; //zmienione na 13.05.2024
                string destinationFile = @"C:/copylogi/" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @"/" + @serial + @"-" + @"(" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @" " + @stop.Hour + @"-" + @stop.Minute + @"-" + @stop.Second + @")" + @".Tars";

               
                if (Directory.Exists(@"C:/copylogi/" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @"/"))       //sprawdzanie czy sciezka istnieje
                {
                    ;
                }
                else
                    
                    System.IO.Directory.CreateDirectory(@"C:/copylogi/" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @"/"); //jeśli nie to ją tworzy

                File.Copy(sourceFile, destinationFile, true);
            }
            catch (IOException iox)
            {
                MessageBox.Show(iox.Message);
            }
        }

        public static void SaveQC2(string serial)
        {
            try
            {
                //JEMS
                string sciezka = @"\\AWECN1KWIPAR40\\parser\\Generic file\";      //definiowanie ścieżki do której zapisywane są logi
                DateTime stop = DateTime.Now.AddSeconds(1);
                if (Directory.Exists(sciezka))       //sprawdzanie czy sciezka istnieje
                {
                    ;
                }
                else
                    System.IO.Directory.CreateDirectory(sciezka); //jeśli nie to ją tworzy
                if (serial != null)
                    serial = Regex.Replace(serial, @"\s+", string.Empty);
                //zmienić na prawidłowy dla JDOC
                //using (StreamWriter sw = new StreamWriter("C:/tars/" + serial + "-" + "(" + stop.Day + "-" + stop.Month + "-" + stop.Year + " " + stop.Hour + "-" + stop.Minute + "-" + stop.Second + ")" + ".Tars"))
                using (StreamWriter sw = new StreamWriter(@"\\AWECN1KWIPAR40\\parser\\Generic file\" + serial + "-" + "(" + stop.Day + "-" + stop.Month + "-" + stop.Year + " " + stop.Hour + "-" + stop.Minute + "-" + stop.Second + ")" + ".Tars")) //zmienione na 13.05.2024
                {

                    sw.WriteLine($"S{serial}");
                    sw.WriteLine("CEVBOX");
                    sw.WriteLine($"NEVBOX_QC2_21B-1");
                    sw.WriteLine($"PQC2");
                    sw.WriteLine("Ooperator");
                    sw.WriteLine("TP");
                    sw.WriteLine("[" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                    sw.WriteLine("]" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                }
                //zmienić na prawidłowy dla JDOC
                //string sourceFile = @"C:/tars/" + serial + @"-" + @"(" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @" " + @stop.Hour + @"-" + @stop.Minute + @"-" + @stop.Second + @")" + @".Tars";
                string sourceFile = @"\\AWECN1KWIPAR40\\parser\\Generic file\" + serial + @"-" + @"(" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @" " + @stop.Hour + @"-" + @stop.Minute + @"-" + @stop.Second + @")" + @".Tars";
                //zmienić na prawidłowy dla JDOC
                string destinationFile = @"C:/copylogi/" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @"/" + @serial + @"-" + @"(" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @" " + @stop.Hour + @"-" + @stop.Minute + @"-" + @stop.Second + @")" + @".Tars";
                //zmienić na prawidłowy dla JDOC
                if (Directory.Exists(@"C:/copylogi/" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @"/"))       //sprawdzanie czy sciezka istnieje
                {
                    ;
                }
                else
                    //zmienić na prawidłowy dla JDOC
                    System.IO.Directory.CreateDirectory(@"C:/copylogi/" + @stop.Day + @"-" + @stop.Month + @"-" + @stop.Year + @"/"); //jeśli nie to ją tworzy

                File.Copy(sourceFile, destinationFile, true);
            }
            catch (IOException iox)
            {
                MessageBox.Show(iox.Message);
            }
        }

        public static int WriteActualSnToTxt(string contentToSave, string fileName)
        {
            try
            {
                contentToSave = System.Text.RegularExpressions.Regex.Replace(contentToSave, @"\s+", string.Empty);

                using (StreamWriter sw = new StreamWriter(fileName + @".txt", true))
                {
                    
                    sw.WriteLine(MainWindow.Barcode+ ">" + contentToSave);

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                return 0;
            }

            return 1;
        }

        public static async Task SaveLogAsync()
        {

            while (MainWindow.containerList.Count > 0)
            {
                // Pobierz pierwszy element z listy
                DataContainer container = MainWindow.containerList[0];

                try
            {
                string sciezka = @"\\AWECN1KWIPAR40\\parser\\Generic file\";
                //string sciezka = @"C:\Logi\";
                //
                DateTime stop = container.GetCreationDate();
                string serialNumber = container.GetSerialNumber();
                int index = container.GetIndex();   
                //
                if (!Directory.Exists(sciezka))
                {
                    System.IO.Directory.CreateDirectory(sciezka);
                }
                

                string fileName = $"{serialNumber}_{index}-({stop.Day}-{stop.Month}-{stop.Year} {stop.Hour}-{stop.Minute}-{stop.Second}).Tars";
                string fullPath = Path.Combine(sciezka, fileName);

               
                
                // weryfikacja czy plik o tym samym numerze seryjnym jest w folderze
                bool fileExists = Directory.GetFiles(Path.Combine(sciezka), $"*{serialNumber}*").Length > 0;
                int attempt = 1;
               

                    //pętla dodana w celu opóźnienia zapisu pliku jeśli poprzedni nie został zaciągnięty do JEMS
                    while ( fileExists && attempt <= 60)
                    {

                    if (attempt <= 59)
                    {
                        // MessageBox.Show("Oczekiwanie na odczyt logów przez JEMS");
                    }
                    else if (attempt == 60)
                    {
                        MessageBox.Show("Błąd odczytu logów przez JEMS. \nOdczekaj chwilę i potwierdź. \nSprawdź czy krok został poprawnie zarejestrowany w MES");
                        return;
                    }

                    System.Threading.Thread.Sleep(500); // Oczekiwanie 1 sekund przed ponownym sprawdzeniem
                    fileExists = Directory.GetFiles(Path.Combine(sciezka), $"*{serialNumber}*").Length > 0;
                    attempt++;
                    
                }

                // Zapis danych do pliku
                await container.SaveToFileAsync(fullPath);
                

            }
            catch (IOException iox)
            {
                MessageBox.Show(iox.Message);
                return;
            }

                MainWindow.containerList.RemoveAt(0);
            }

        }
        public class DataContainer 
        {
            
            private List<string> _data;
            private string _serialNumber;
            private DateTime _creationDate;
            private int _index;

            public DataContainer(string serialNumber, int listIndex, string NameOfStep)
            {
                _data = new List<string>();

                var index = listIndex + 1;
                string indexString = index.ToString();
                if (index <= 9) indexString = "0" + indexString;
                _index = index;
                DateTime stop = DateTime.Now;
                _creationDate = stop;

                if (serialNumber != null)
                {
                serialNumber = Regex.Replace(serialNumber, @"\s+", string.Empty);
                _serialNumber = serialNumber;
                }
                

                /*
                // tymczasowy zapis danych do obiektu
                DataContainer dataContainer = new DataContainer(serial, index, stop);

                dataContainer.AddData($"S{_serialNumber}");
                dataContainer.AddData("CEVBOX");
                dataContainer.AddData($"N{System.Environment.MachineName}_{NameOfStep.Substring(NameOfStep.Length - 2)}_s{indexString}");
                dataContainer.AddData($"P{NameOfStep}_s{indexString}");
                dataContainer.AddData("Ooperator");
                //if (MainWindow.ScrewsList[listIndex].Status == 1)
                dataContainer.AddData("TP");
                dataContainer.AddData("MTargetTorque");
                //dataContainer.AddData($"d{MainWindow.ScrewsList[listIndex].TargetTorque}");
                dataContainer.AddData("MConvertedTorque");
                //dataContainer.AddData($"d{MainWindow.ScrewsList[listIndex].ConvertedTorque}");
                dataContainer.AddData("MTargetSpeed");
                //dataContainer.AddData($"d{MainWindow.ScrewsList[listIndex].TargetSpeed}");
                dataContainer.AddData("MA1");
                //dataContainer.AddData($"d{MainWindow.ScrewsList[listIndex].A1}");
                dataContainer.AddData("MA2");
                //dataContainer.AddData($"d{MainWindow.ScrewsList[listIndex].A2}");
                dataContainer.AddData("MA3");
                //dataContainer.AddData($"d{MainWindow.ScrewsList[listIndex].A3}");
                dataContainer.AddData("MTorqueLimitInPercent");
                //dataContainer.AddData($"d{MainWindow.ScrewsList[listIndex].TorqueMin}");
                dataContainer.AddData("[" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                dataContainer.AddData("]" + stop.ToString("yyyy-MM-dd HH:mm:ss"));

                MainWindow.containerList.Add(dataContainer);
                */

                AddData($"S{_serialNumber}");
                AddData("CEVBOX");
                AddData($"N{System.Environment.MachineName}_{NameOfStep.Substring(NameOfStep.Length - 2)}_s{indexString}");
                AddData($"P{NameOfStep}_s{indexString}");
                AddData("Ooperator");
                if (MainWindow.ScrewsList[listIndex].Status == 1)
                    AddData("TP");
                AddData("MTargetTorque");
                AddData($"d{MainWindow.ScrewsList[listIndex].TargetTorque}");
                AddData("MConvertedTorque");
                AddData($"d{MainWindow.ScrewsList[listIndex].ConvertedTorque}");
                AddData("MTargetSpeed");
                AddData($"d{MainWindow.ScrewsList[listIndex].TargetSpeed}");
                AddData("MA1");
                AddData($"d{MainWindow.ScrewsList[listIndex].A1}");
                AddData("MA2");
                AddData($"d{MainWindow.ScrewsList[listIndex].A2}");
                AddData("MA3");
                AddData($"d{MainWindow.ScrewsList[listIndex].A3}");
                AddData("MTorqueLimitInPercent");
                AddData($"d{MainWindow.ScrewsList[listIndex].TorqueMin}");
                AddData("[" + stop.ToString("yyyy-MM-dd HH:mm:ss"));
                AddData("]" + stop.ToString("yyyy-MM-dd HH:mm:ss"));

                //zapis kopii pliku log
                SaveCopyLog(serialNumber, listIndex, NameOfStep);

            }

            public void AddData(string line)
            {
                _data.Add(line);
            }
            public string GetSerialNumber()
            {
                return _serialNumber;
            }

            // Metoda dostępu do odczytu index
            public int GetIndex()
            {
                return _index;
            }

            // Metoda dostępu do odczytu creationDate
            public DateTime GetCreationDate()
            {
                return _creationDate;
            }

         
            public async Task SaveToFileAsync(string filePath)
            {
                using (StreamWriter sw = new StreamWriter(filePath))
                {
                    foreach (var line in _data)
                    {
                        await sw.WriteLineAsync(line);
                    }
                }
                _data.Clear(); // Clear the data after successful save
            }

        }

    }
}

