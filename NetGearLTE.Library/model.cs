using System;
using System.Text.Json.Nodes;

namespace NetGearLTE.Library
{
    /// <summary>
    /// The values we use from the modem's model.json. Models disagree on the types and layout of the
    /// rest, and on whether numbers are quoted, so only these are read. Null means "not reported".
    /// </summary>
    public class Model
    {
        public string WanIP { get; private set; }
        public long? SmsCount { get; private set; }
        public long? SmsUnread { get; private set; }

        public string Total { get; private set; }
        public long? Tx { get; private set; }
        public long? Rx { get; private set; }
        public long? BillingCycleLimit { get; private set; }
        public long? BillingCycleRemainder { get; private set; }
        public long? DataTransferred { get; private set; }

        public long? Rssi { get; private set; }
        public long? Bars { get; private set; }
        public long? Rscp { get; private set; }
        public long? Ecio { get; private set; }
        public long? Rsrp { get; private set; }
        public long? Rsrq { get; private set; }
        public long? Sinr { get; private set; }
        public long? Quality { get; private set; }

        public static Model Parse(string json)
        {
            JsonNode root = JsonNode.Parse(json);
            JsonNode wwan = root?["wwan"];
            JsonNode usage = wwan?["dataUsage"]?["generic"];
            if (usage == null)
            {
                throw new InvalidOperationException("The modem returned no data. Check the password.");
            }

            // LB2120: three separate values. LM1200: one object.
            JsonNode transferred = wwan["dataTransferred"];
            JsonObject split = transferred as JsonObject;
            JsonNode signal = wwan["signalStrength"];

            return new Model
            {
                WanIP = wwan["IP"]?.ToString(),
                SmsCount = Number(root["sms"]?["msgCount"]),
                SmsUnread = Number(root["sms"]?["unreadMsgs"]),

                Total = (split != null ? split["totalb"] : transferred)?.ToString(),
                Tx = Number(split != null ? split["txb"] : wwan["dataTransferredTx"]),
                Rx = Number(split != null ? split["rxb"] : wwan["dataTransferredRx"]),
                BillingCycleLimit = Number(usage["billingCycleLimit"]),
                BillingCycleRemainder = Number(usage["billingCycleRemainder"]),
                DataTransferred = Number(usage["dataTransferred"]),

                Rssi = Number(signal?["rssi"]),
                Bars = Number(signal?["bars"]),
                Rscp = Number(signal?["rscp"]),
                Ecio = Number(signal?["ecio"]),
                Rsrp = Number(signal?["rsrp"]),
                Rsrq = Number(signal?["rsrq"]),
                Sinr = Number(signal?["sinr"]),
                Quality = Number(root["wwanadv"]?["radioQuality"]),
            };
        }

        private static long? Number(JsonNode node) =>
            long.TryParse(node?.ToString(), out long value) ? value : null;
    }
}
