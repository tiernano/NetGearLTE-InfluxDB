using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using ByteSizeLib;
using Flurl;
using Flurl.Http;
using InfluxDB.Collector;
using Serilog;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;

namespace NetGearLTE
{
    class Program
    {
        static void Main(string[] args)
        {
            IConfiguration config = new ConfigurationBuilder().AddJsonFile("appsettings.json").AddEnvironmentVariables().Build();

            Settings settings = config.GetRequiredSection("Settings").Get<Settings>();



            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File("consoleapp.log")
                .WriteTo.Console()
                .CreateLogger();

            string baseUrl = settings.netgear.url;
            string password = settings.netgear.password;

            NetGearLTE.Library.Client client = new Library.Client(baseUrl, password);


            Log.Logger.Debug("Calling out to telegraf");
            Metrics.Collector = new CollectorConfiguration()
                .Tag.With("host", Environment.GetEnvironmentVariable("COMPUTERNAME"))
                .Batch.AtInterval(TimeSpan.FromSeconds(30))
                .WriteTo.InfluxDB(settings.influxdb.url, settings.influxdb.database)
                .CreateCollector();


            while (true)
            {
                try
                {
                    var model = client.GetModel();

                    Log.Logger.Debug($"WANIP: {model.WanIP} SMS count: {model.SmsCount} Unread: {model.SmsUnread}");
                    Log.Logger.Debug($"total: {model.Total} tx: {model.Tx} rx: {model.Rx}");
                    Log.Logger.Debug($"billing cycle: {model.DataTransferred} used of {model.BillingCycleLimit}");

                    Write("ltedata",
                        new Dictionary<string, object>
                        {
                        { "tx", model.Tx },
                        { "rx", model.Rx },
                        { "total", model.Total },
                        { "billingCycleLimit", model.BillingCycleLimit },
                        { "dataTransferred", model.DataTransferred },
                        { "billingCycleRemainder", model.BillingCycleRemainder }
                        });
                    Log.Logger.Debug("Wrote Data Trasfer Data");

                    Write("signalStrength",
                        new Dictionary<string, object>
                        {
                        { "rssi", model.Rssi },
                        { "bars", model.Bars },
                        { "rscp", model.Rscp },
                        { "ecio", model.Ecio },
                        { "rsrp", model.Rsrp },
                        { "rsrq", model.Rsrq },
                        { "sinr", model.Sinr },
                        { "quality", model.Quality }
                        });

                    Log.Logger.Debug("Wrote Signnal info");

                    Log.Logger.Debug("waiting 30 seconds");
                }
                catch (Exception ex)
                {
                    Log.Logger.Error(ex, "Error when either talking to modem or writing to InfluxDB");
                }

                Thread.Sleep(30000);

            }

        }

        // Leaves out anything the modem did not report
        static void Write(string measurement, Dictionary<string, object> fields)
        {
            var reported = fields.Where(f => f.Value != null).ToDictionary(f => f.Key, f => f.Value);
            if (reported.Count > 0)
            {
                Metrics.Write(measurement, reported);
            }
        }
        

    }


    public class Settings
    {
        public Netgear netgear { get; set; }
        public Influxdb influxdb { get; set; }
    }

    public class Netgear
    {
        public string url { get; set; }
        public string password { get; set; }
    }

    public class Influxdb
    {
        public string url { get; set; }
        public string database { get; set; }
    }

}
