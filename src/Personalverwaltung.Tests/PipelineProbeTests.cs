// Temporärer Test für #23 (AK 2): zeigt, dass ein roter Test die Pipeline rot macht. Wird sofort wieder entfernt.
public class PipelineProbeTests
{
    [Fact]
    public void AbsichtlichFehlschlagend() => Assert.Fail("Absichtlich rot: Prüfung der Pipeline für #23");
}
