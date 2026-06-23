using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace EvBoxScrewdrivers
{
    public class ActivityData
    {
        public int Lp { get; set; }
        public string ComputerName { get; set; }
        public string ProductName { get; set; }
        public string ActivityName { get; set; }
        public string ActivityDescription { get; set; }
        public string ImageName { get; set; }
        public int Model { get; set; }
        public int NumberOfScrews { get; set; }
        public int Preset { get; set; }
        public int AngleMin { get; set; }
        public int? SqrewdriverNumber { get; set; }
        public int? LimitMinTime { get; set; }
        public bool? MessageDisplay { get; set; }

        // Konstruktor inicjalizujący obiekt ActivityData
        public ActivityData(int lp, string computerName, string productName, string activityName, string activityDescription, string imageName, int model, int numberOfScrews, int preset, int angleMin, int? sqrewdriverNumber, int? limitMinTime, bool messageDisplay)
        {
            Lp = lp;
            ComputerName = computerName;
            ProductName = productName;
            ActivityName = activityName;
            ActivityDescription = activityDescription;
            ImageName = imageName;
            Model = model;
            NumberOfScrews = numberOfScrews;
            Preset = preset;
            AngleMin = angleMin;
            SqrewdriverNumber = sqrewdriverNumber;
            LimitMinTime = limitMinTime;
            MessageDisplay = messageDisplay; // Nowa właściwość
    }
    }

    public static class DownloadJsonFile
    {
        public static List<ActivityData> OpenJsonFile()
        {
            //string stationsSettingsFileLocation = "C:\\Users\\3419803\\OneDrive - Jabil\\Desktop\\Mapa danych\\Wkrętaki\\Dokumentacja\\StationsSettings.json";
            string stationsSettingsFileLocation = "StationsSettings.json";

            try
            {
                // Odczytanie zawartości pliku JSON
                string jsonContent = File.ReadAllText(stationsSettingsFileLocation);

                // Deserializacja JSON do obiektu JObject
                JObject jsonObject = JsonConvert.DeserializeObject<JObject>(jsonContent);

                // Sprawdzenie, czy istnieje klucz 'StationsSettings'
                if (jsonObject["StationsSettings"] != null)
                {
                    // Deserializacja zawartości klucza 'StationsSettings' do listy obiektów ActivityData
                    List<ActivityData> activityDataList = jsonObject["StationsSettings"].ToObject<List<ActivityData>>();

                    return activityDataList;
                }
                else
                {
                    Console.WriteLine("Key 'StationsSettings' not found in the JSON file.");
                    return null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading JSON file: {ex.Message}");
                return null;
            }
        }
        public static int? FindModelByComputerAndProductName(List<ActivityData> activityDataList, string computerName, string productName)
        {
          //  computerName = "PLKWIM0P16B2WK1";
            var activity = activityDataList.FirstOrDefault(a => a.ComputerName == computerName && a.ProductName == productName);
            return activity?.Model;
        }
        public static void FindAndAddActivities(List<ActivityData> activityDataList, string computerName, string productName)
        {
            // Tworzenie nowej listy i czyszczenie starej zawartości
            MainWindow.ListOfActivities = new List<Activity>();
            computerName = "PLKWIM0P17B4WK1";
         //   computerName = "PLKWIM0P16S2WK1";
            //productName = "DTR2000052533";
            var activities = activityDataList.Where(a => a.ComputerName == computerName && a.ProductName == productName);

            foreach (var activityData in activities)
            {
                MainWindow.ListOfActivities.Add(new Activity
                {
                    Name = activityData.ActivityName,
                    CountOfScrews = activityData.NumberOfScrews,
                 //   CountOfScrews = 28,
                    AnleMin = activityData.AngleMin,
                    Preset = activityData.Preset,
                    SentInJems = false,
                    MessageDisplay = activityData.MessageDisplay
                });
            }
        }
        public static string? FindImageNameByComputerAndProductName(List<ActivityData> activityDataList, string computerName, string productName)
        {
            
            var activity = activityDataList.FirstOrDefault(a => a.ComputerName == computerName && a.ProductName == productName);
            return activity?.ImageName;

        }
    }
    
   
}
