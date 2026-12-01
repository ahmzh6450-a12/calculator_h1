using System;

namespace calculator_h1.Core
{
    public sealed class HistoryEntry
    {
        public string Expression { get; private set; }
        public double Result { get; private set; }
        public DateTime Timestamp { get; private set; }

        public HistoryEntry(string expression, double result)
        {
            Expression = expression;
            Result = result;
            Timestamp = DateTime.Now;
        }
    }
}
