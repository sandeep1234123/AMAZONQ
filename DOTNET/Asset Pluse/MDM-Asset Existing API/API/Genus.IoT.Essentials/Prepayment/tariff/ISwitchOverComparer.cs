namespace Genus.IoT.Essentials.Prepayment
{
    public interface ISwitchOverComparer
    {
        bool ShouldSwitchNow(Subject subject);
    }
}
