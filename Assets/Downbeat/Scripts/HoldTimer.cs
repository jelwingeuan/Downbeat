namespace Downbeat
{
    /// <summary>Fires once when a button combination has been held for a time. Release to re-arm.</summary>
    public sealed class HoldTimer
    {
        readonly double seconds;
        double since = double.NaN;
        bool fired;

        public HoldTimer(double seconds) => this.seconds = seconds;

        public bool Update(bool held, double now)
        {
            if (!held)
            {
                since = double.NaN;
                fired = false;
                return false;
            }

            if (double.IsNaN(since)) since = now;
            if (fired || now - since < seconds) return false;
            fired = true;
            return true;
        }
    }
}
