using NetGearLTE.Library;

namespace NetGearLTE.Tests;

public class ModelTests
{
    [Fact]
    public void ReadsSeparateTransferValues()
    {
        var model = Model.Parse("""
            {"wwan":{"IP":"10.0.0.5","dataTransferred":"300","dataTransferredTx":"100","dataTransferredRx":"200",
              "dataUsage":{"generic":{"billingCycleRemainder":"27","billingCycleLimit":5000000000,"dataTransferred":42}},
              "signalStrength":{"rssi":-70,"bars":4}},
             "wwanadv":{"radioQuality":52},"sms":{"msgCount":3,"unreadMsgs":1}}
            """);

        Assert.Equal("300", model.Total);
        Assert.Equal(100, model.Tx);
        Assert.Equal(200, model.Rx);
        Assert.Equal(27, model.BillingCycleRemainder);
        Assert.Equal(5000000000, model.BillingCycleLimit);
        Assert.Equal(-70, model.Rssi);
        Assert.Equal(52, model.Quality);
        Assert.Equal(3, model.SmsCount);
        Assert.Null(model.Sinr);
    }

    [Fact]
    public void ReadsLm1200TransferObject()
    {
        var model = Model.Parse("""
            {"general":{"systemAlertList":{"count":0}},
             "wwan":{"dataTransferred":{"totalb":"345036","rxb":"184700","txb":"160336"},
              "dataUsage":{"generic":{"billingCycleRemainder":27}}}}
            """);

        Assert.Equal("345036", model.Total);
        Assert.Equal(160336, model.Tx);
        Assert.Equal(184700, model.Rx);
        Assert.Equal(27, model.BillingCycleRemainder);
    }

    [Fact]
    public void RejectsAnswerWithoutData() =>
        Assert.Throws<InvalidOperationException>(() => Model.Parse("""{"session":{"userRole":"Guest"}}"""));
}
