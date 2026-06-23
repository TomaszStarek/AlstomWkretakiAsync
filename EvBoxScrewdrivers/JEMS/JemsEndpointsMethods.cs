using EvBoxScrewdrivers.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;

namespace EvBoxScrewdrivers.JEMS
{
    public class JemsEndpointsMethods
    {
        public static string WipStartTime { get; set; } = "0";
        public static string AddMeasurmentsTime { get; set; } = "0";
        public static string WipCompleteTime { get; set; } = "0";

        public static int Id { get; set; }
        public static string MaterialName { get; set; }

        // FIX #9: lock do ochrony współdzielonego measurements2
        public static readonly object measurements2Lock = new object();

        // Deklaracja measurements2 tutaj (jeśli była w innym pliku – przenieś tutaj i usuń tamtą)
        public static JArray measurements2 = new JArray();

        private readonly ApiJems _api;

        public JemsEndpointsMethods()
        {
            _api = new ApiJems(
                "https://kwi-prd.jemsms.corp.jabil.org/api-external-api/",
                "SVCKWI_JEMSMEALSTOM",
                "w'(PrjKzD,37hU+lh30X}e|Gq");


            if ((DateTime.Now - ApiJems.TokenCreationTime).TotalHours > 8)
            {
                _api.GetTokenSync();
            }
        }

        // ------------------------------------------------------------------ //

        public bool OkToStart(string resourceName)
        {
            var (content, isSuccess, _, _) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"/api/Wips/{Id}/oktostart?resourceName={resourceName}",
                HttpMethod.Get);

            if (!isSuccess)
            {
                Save.WriteActualSnToTxt($"{Id}> Błąd zapytania OkToStart, {content}", "error");
                return false;
            }

            var result = JsonConvert.DeserializeObject<Data.OkToStart.wips>(content);
            if (result?.okToStart == true)
                return true;

            Save.WriteActualSnToTxt($"{Id}> NOK OkToStart, {content}", "error");
            return false;
        }

        // ------------------------------------------------------------------ //

        public bool AddFailLabel(string sn, string resource)
        {
            var date = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            JObject body = new JObject
            {
                { "symptomLabel",     sn       },
                { "failureMessage",   resource },
                { "wipId",            Id       },
                { "failureDateTime",  date     }
            };

            var (content, isSuccess, _, _) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"/api/Wips/{Id}/operations/current/failure",
                HttpMethod.Post,
                body);

            if (!isSuccess)
                throw new InvalidOperationException(
                    $"Błąd API: operations/current/failure dla: {resource}\n{content}");

            return true;
        }

        // ------------------------------------------------------------------ //

        public bool CompleteWip()
        {
            var date = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            JObject body = new JObject
            {
                { "wipId",          Id   },
                { "endDateTime",    date },
                { "isSingleWipMode", true }
            };

            var (content, isSuccess, _, elapsed) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"/api/Wips/{Id}/complete",
                HttpMethod.Post,
                body);

            WipCompleteTime = elapsed;
            Save.WriteActualSnToTxt($"WipComplete {Id}: {elapsed}s  {content}", "apiTime");

            if (!isSuccess)
                throw new InvalidOperationException($"Błąd CompleteWip\n{content}");

            return true;
        }

        // ------------------------------------------------------------------ //

        public bool AddMeasurementsToBody(string serial, int listIndex, string activityName)
        {
            try
            {
                var screw = MainWindow.ScrewsList[listIndex];
                string lbl(string suffix) => $"{activityName}_{listIndex + 1}_{suffix}";

                JObject Meas(string label, object data, int unitId) => new JObject
                {
                    { "measurementLabel",    label  },
                    { "measurementData",     JToken.FromObject(data) },
                    { "measurementUnitId",   unitId },
                    { "measurementUnitName", ""     },
                    { "parametricFlag",      true   },
                    { "failOnLimits",        false  },
                    { "measureStatus",       "Pass" }
                };

                // FIX #9: wszystkie zapisy do measurements2 pod lockiem
                lock (measurements2Lock)
                {
                    measurements2.Add(Meas(lbl("A1"), screw.A1, 128));
                    measurements2.Add(Meas(lbl("A2"), screw.A2, 128));
                    measurements2.Add(Meas(lbl("A3"), screw.A3, 128));
                    measurements2.Add(Meas(lbl("TargetTorque"), screw.TargetTorque * 10, 218));
                    measurements2.Add(Meas(lbl("ConvertedTorque"), screw.ConvertedTorque * 10, 218));
                    measurements2.Add(Meas(lbl("TargetSpeed"), screw.TargetSpeed, 84));
                    measurements2.Add(Meas(lbl("TorqueLimitInPercent"), screw.TorqueMin, 91));
                }

                return true;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Błąd budowania pomiarów dla śruby {listIndex}", ex);
            }
        }

        // ------------------------------------------------------------------ //

        public bool AddMesurements()
        {
            JObject body;

            // FIX #9: odczyt measurements2 też pod lockiem – robimy snapshot żeby
            // nie trzymać locka podczas wolnego wywołania HTTP
            lock (measurements2Lock)
            {
                body = new JObject
                {
                    { "wipId",        Id                              },
                    { "measurements", new JArray(measurements2) }   // kopia tablicy
                };
            }

            var (content, isSuccess, _, elapsed) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"/api/Wips/{Id}/AddMeasurements",
                HttpMethod.Post,
                body);

            AddMeasurmentsTime = elapsed;

            if (!isSuccess)
                throw new InvalidOperationException($"Błąd AddMeasurements\n{content}");

            return true;
        }

        // ------------------------------------------------------------------ //

        public bool AddMesurements(string serial, int listIndex, string activityName)
        {
            var screw = MainWindow.ScrewsList[listIndex];
            string lbl(string s) => $"{activityName}_{listIndex + 1}_{s}";

            JObject Meas(string label, object data, int unitId, bool failOnLimits = true) => new JObject
            {
                { "measurementLabel",    label  },
                { "measurementData",     JToken.FromObject(data) },
                { "measurementUnitId",   unitId },
                { "measurementUnitName", "Bar"  },
                { "parametricFlag",      true   },
                { "failOnLimits",        failOnLimits },
                { "lowerLimit",          "0"    },
                { "upperLimit",          "1000000" },
                { "measurementMessage",  "Pressure within acceptable range" },
                { "measureStatus",       "Pass" },
                { "expectedValue",       "1"    }
            };

            // Ta metoda buduje lokalną tablicę – nie dotyka measurements2, brak locka
            JArray measurements = new JArray
            {
                Meas(lbl("A1"),                  screw.A1,           128),
                Meas(lbl("A2"),                  screw.A2,           128),
                Meas(lbl("A3"),                  screw.A3,             8),
                Meas(lbl("TargetTorque"),         screw.TargetTorque,  4),
                Meas(lbl("ConvertedTorque"),      screw.ConvertedTorque, 5),
                Meas(lbl("TargetSpeed"),          screw.TargetSpeed,   9),
                Meas(lbl("TorqueLimitInPercent"), screw.TorqueMin,     7)
            };

            JObject body = new JObject
            {
                { "wipId",        Id           },
                { "measurements", measurements }
            };

            var (content, isSuccess, _, elapsed) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"/api/Wips/{Id}/AddMeasurements",
                HttpMethod.Post,
                body);

            AddMeasurmentsTime = elapsed;

            if (!isSuccess)
                throw new InvalidOperationException(
                    $"Błąd AddMeasurements dla śruby nr {listIndex}\n{content}");

            return true;
        }

        // ------------------------------------------------------------------ //

        public bool OperationHistories()
        {
            var (content, isSuccess, _, _) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"api/Wips/{Id}/OperationHistories",
                HttpMethod.Get);

            if (!isSuccess)
                throw new InvalidOperationException($"Błąd OperationHistories\n{content}");

            var result = JsonConvert.DeserializeObject<Data.histories>(content);

            foreach (var activity in MainWindow.ListOfActivities)
            {
                activity.SentInJems = result.Wips
                    .Any(w => w.OperationHistories?
                        .Any(op => op.Resource == activity.Name) == true);
            }

            return true;
        }

        // ------------------------------------------------------------------ //

        public bool WipId(string sn)
        {
            var (content, isSuccess, _, _) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"api/Wips/GetWipIdBySerialNumber?SiteName=Kwidzyn&CustomerName=ALSTOM&SerialNumber={sn}",
                HttpMethod.Get);

            if (!isSuccess)
            {
                Save.WriteActualSnToTxt($"{Id}> Błąd GetWipId dla: {sn}, {content}", "error");
                return false;
            }

            var results = JsonConvert.DeserializeObject<List<Data.WipIdResults>>(content);
            var first = results?.FirstOrDefault();

            if (first == null || first.WipId <= 0 || (first.MaterialName?.Length ?? 0) <= 5)
            {
                Save.WriteActualSnToTxt($"{Id}> Błąd GetWipId dla: {sn}, {content}", "error");
                return false;
            }

            Id = first.WipId;
            MaterialName = first.MaterialName;
            return true;
        }

        // ------------------------------------------------------------------ //

        public bool StartWip(string sn, string resourceName)
        {
            var body = new JObject
            {
                { "wipId",                Id           },
                { "serialNumber",         sn           },
                { "resourceName",         resourceName },
                { "isSingleWipMode",      true         },
                { "shouldSkipValidation", false        }
            };

            var (content, isSuccess, _, elapsed) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"/api/Wips/{Id}/start",
                HttpMethod.Post,
                body);

            WipStartTime = elapsed;

            if (!isSuccess)
            {
                MainWindow.WipStartResult = false;
                Save.WriteActualSnToTxt($"{Id}> Błąd StartWip dla: {resourceName}, {content}", "error");
                return false;
            }

            MainWindow.WipStartResult = true;
            return true;
        }

        // ------------------------------------------------------------------ //

        public bool AbortWip()
        {
            var body = new JObject
            {
                { "wipId",           Id   },
                { "isSingleWipMode", true }
            };

            var (content, isSuccess, _, elapsed) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"/api/Wips/{Id}/abort",
                HttpMethod.Post,
                body);

            WipStartTime = elapsed;

            if (!isSuccess)
                throw new InvalidOperationException($"Błąd Abort dla Id: {Id}\n{content}");

            return true;
        }

        // ------------------------------------------------------------------ //

        public bool CompleteWipWithMeasurments(string serial, int listIndex)
        {
            var screw = MainWindow.ScrewsList[listIndex];

            // Lokalna tablica – nie dotyka measurements2, brak locka
            JArray measurements = new JArray
            {
                new JObject
                {
                    { "measurementLabel",   "A1"  },
                    { "measurementData",    "21"  },
                    { "measurementUnitId",  1     },
                    { "measurementUnitName", ""   },
                    { "parametricFlag",     true  },
                    { "failOnLimits",       true  },
                    { "lowerLimit",         "0"   },
                    { "upperLimit",         "1000000" },
                    { "measurementMessage", "Temperature within acceptable range" },
                    { "measureStatus",      "Pass" },
                    { "expectedValue",      "1000" }
                },
                new JObject
                {
                    { "measurementLabel",   "A2"  },
                    { "measurementData",    "80"  },
                    { "measurementUnitId",  2     },
                    { "measurementUnitName", ""   },
                    { "parametricFlag",     true  },
                    { "failOnLimits",       true  },
                    { "lowerLimit",         "0"   },
                    { "upperLimit",         "100000000" },
                    { "measurementMessage", "Pressure within acceptable range" },
                    { "measureStatus",      "Pass" },
                    { "expectedValue",      "1000" }
                },
                new JObject
                {
                    { "measurementLabel",   "TargetTorque" },
                    { "measurementData",    "1"            },
                    { "measurementUnitId",  4              },
                    { "measurementUnitName", "Bar"         },
                    { "parametricFlag",     true           },
                    { "failOnLimits",       true           },
                    { "lowerLimit",         "0"            },
                    { "upperLimit",         "10"           },
                    { "measurementMessage", "Pressure within acceptable range" },
                    { "measureStatus",      "Pass"         },
                    { "expectedValue",      "1"            }
                }
            };

            var date = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            JObject body = new JObject
            {
                { "wipId",           Id           },
                { "endDateTime",     date         },
                { "isSingleWipMode", true         },
                { "measurements",    measurements }
            };

            var (content, isSuccess, _, elapsed) = _api.ExecuteApiBody(
                ApiJems.Token,
                $"/api/Wips/{Id}/complete",
                HttpMethod.Post,
                body);

            WipCompleteTime = elapsed;

            if (!isSuccess)
                throw new InvalidOperationException($"Błąd CompleteWipWithMeasurements\n{content}");

            return true;
        }
    }
}