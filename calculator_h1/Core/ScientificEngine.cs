using System;
using System.Globalization;

namespace calculator_h1.Core
{
    public enum AngleUnit
    {
        Degrees,
        Radians
    }

    public sealed class ScientificEngine
    {
        private double memory;

        public AngleUnit AngleMode { get; set; }
        public bool HasMemoryValue { get; private set; }

        public ScientificEngine()
        {
            AngleMode = AngleUnit.Degrees;
        }

        public bool TryEvaluate(string expression, out double result, out string error)
        {
            result = 0;
            error = null;

            if (string.IsNullOrWhiteSpace(expression))
            {
                error = "أدخل تعبيرًا رياضيًا أولًا.";
                return false;
            }

            try
            {
                result = new ExpressionParser(this, expression).Parse();
                return true;
            }
            catch (ExpressionException ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public bool TryApplyUnary(string operation, double value, out double result, out string error)
        {
            result = 0;
            error = null;

            if (!IsFinite(value))
            {
                error = "القيمة المدخلة خارج النطاق العددي المدعوم.";
                return false;
            }

            switch (operation)
            {
                case "±":
                case "+/-":
                    result = -value;
                    break;
                case "%":
                case "percent":
                    result = value / 100;
                    break;
                case "sin":
                    result = Math.Sin(ToRadians(value));
                    break;
                case "cos":
                    result = Math.Cos(ToRadians(value));
                    break;
                case "tan":
                    result = Math.Tan(ToRadians(value));
                    break;
                case "log":
                    if (value <= 0)
                    {
                        error = "يجب أن يكون مدخل اللوغاريتم أكبر من صفر.";
                        return false;
                    }
                    result = Math.Log10(value);
                    break;
                case "ln":
                    if (value <= 0)
                    {
                        error = "يجب أن يكون مدخل اللوغاريتم الطبيعي أكبر من صفر.";
                        return false;
                    }
                    result = Math.Log(value);
                    break;
                case "√":
                case "sqrt":
                    if (value < 0)
                    {
                        error = "لا يمكن حساب الجذر التربيعي لعدد سالب.";
                        return false;
                    }
                    result = Math.Sqrt(value);
                    break;
                case "x²":
                case "square":
                    result = value * value;
                    break;
                case "x³":
                case "cube":
                    result = value * value * value;
                    break;
                case "1/x":
                case "reciprocal":
                    if (value == 0)
                    {
                        error = "لا يمكن حساب مقلوب الصفر.";
                        return false;
                    }
                    result = 1 / value;
                    break;
                case "10ˣ":
                case "10^x":
                    result = Math.Pow(10, value);
                    break;
                case "|x|":
                case "abs":
                    result = Math.Abs(value);
                    break;
                case "n!":
                case "!":
                    if (value < 0 || value != Math.Floor(value))
                    {
                        error = "المضروب يتطلب عددًا صحيحًا غير سالب.";
                        return false;
                    }
                    if (value > 170)
                    {
                        error = "المضروب مدعوم للأعداد حتى 170 فقط.";
                        return false;
                    }
                    result = Factorial((int)value);
                    break;
                default:
                    error = "العملية العلمية غير معروفة.";
                    return false;
            }

            if (!IsFinite(result))
            {
                error = "النتيجة خارج النطاق العددي المدعوم.";
                result = 0;
                return false;
            }

            return true;
        }

        public string FormatResult(double value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        public void MemoryClear()
        {
            memory = 0;
            HasMemoryValue = false;
        }

        public double MemoryRecall()
        {
            return memory;
        }

        public bool TryMemoryStore(double value, out string error)
        {
            if (!IsFinite(value))
            {
                error = "لا يمكن حفظ قيمة خارج النطاق العددي المدعوم.";
                return false;
            }

            memory = value;
            HasMemoryValue = true;
            error = null;
            return true;
        }

        public bool TryMemoryAdd(double value, out string error)
        {
            return UpdateMemory(value, false, out error);
        }

        public bool TryMemorySubtract(double value, out string error)
        {
            return UpdateMemory(value, true, out error);
        }

        private bool UpdateMemory(double value, bool subtract, out string error)
        {
            if (!IsFinite(value))
            {
                error = "لا يمكن إضافة قيمة خارج النطاق العددي المدعوم إلى الذاكرة.";
                return false;
            }

            double updatedMemory = subtract ? memory - value : memory + value;
            if (!IsFinite(updatedMemory))
            {
                error = "نتيجة عملية الذاكرة خارج النطاق العددي المدعوم.";
                return false;
            }

            memory = updatedMemory;
            HasMemoryValue = true;
            error = null;
            return true;
        }

        private double ToRadians(double value)
        {
            return AngleMode == AngleUnit.Degrees
                ? value * Math.PI / 180
                : value;
        }

        private static double Factorial(int value)
        {
            double result = 1;
            for (int i = 2; i <= value; i++)
            {
                result *= i;
            }
            return result;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private sealed class ExpressionParser
        {
            private readonly ScientificEngine engine;
            private readonly string expression;
            private int position;

            public ExpressionParser(ScientificEngine engine, string expression)
            {
                this.engine = engine;
                this.expression = expression;
            }

            public double Parse()
            {
                double result = ParseAdditive();
                SkipWhitespace();
                if (position != expression.Length)
                {
                    throw Error("يوجد رمز غير متوقع: '" + expression[position] + "'.");
                }
                return result;
            }

            private double ParseAdditive()
            {
                double value = ParseMultiplicative();
                while (true)
                {
                    if (Consume('+'))
                    {
                        value = CheckResult(value + ParseMultiplicative());
                    }
                    else if (Consume('-'))
                    {
                        value = CheckResult(value - ParseMultiplicative());
                    }
                    else
                    {
                        return value;
                    }
                }
            }

            private double ParseMultiplicative()
            {
                double value = ParseUnary();
                while (true)
                {
                    if (Consume('*'))
                    {
                        value = CheckResult(value * ParseUnary());
                    }
                    else if (Consume('/'))
                    {
                        double divisor = ParseUnary();
                        if (divisor == 0)
                        {
                            throw Error("لا يمكن القسمة على صفر.");
                        }
                        value = CheckResult(value / divisor);
                    }
                    else if (Consume('%'))
                    {
                        double divisor = ParseUnary();
                        if (divisor == 0)
                        {
                            throw Error("لا يمكن حساب باقي القسمة على صفر.");
                        }
                        value = CheckResult(value % divisor);
                    }
                    else
                    {
                        return value;
                    }
                }
            }

            private double ParseUnary()
            {
                if (Consume('+'))
                {
                    return ParseUnary();
                }
                if (Consume('-') || Consume('±'))
                {
                    return CheckResult(-ParseUnary());
                }

                return ParsePower();
            }

            private double ParsePower()
            {
                double value = ParsePostfix();
                if (Consume('^'))
                {
                    value = CheckResult(Math.Pow(value, ParseUnary()));
                }
                return value;
            }

            private double ParsePostfix()
            {
                double value = ParsePrimary();
                while (true)
                {
                    if (Consume('!'))
                    {
                        value = ApplyUnary("!", value);
                    }
                    else if (Consume('²'))
                    {
                        value = ApplyUnary("x²", value);
                    }
                    else if (Consume('³'))
                    {
                        value = ApplyUnary("x³", value);
                    }
                    else
                    {
                        return value;
                    }
                }
            }

            private double ParsePrimary()
            {
                SkipWhitespace();
                if (Consume('('))
                {
                    double value = ParseAdditive();
                    Expect(')');
                    return value;
                }

                if (position >= expression.Length)
                {
                    throw Error("التعبير غير مكتمل.");
                }

                char current = expression[position];
                if (char.IsDigit(current) || current == '.')
                {
                    return ParseNumber();
                }

                if (char.IsLetter(current) || current == 'π' || current == '√')
                {
                    string name = ParseIdentifier().ToLowerInvariant();
                    if (name == "pi" || name == "π")
                    {
                        return Math.PI;
                    }
                    if (name == "e")
                    {
                        return Math.E;
                    }

                    Expect('(');
                    double argument = ParseAdditive();
                    Expect(')');
                    return ApplyUnary(name, argument);
                }

                throw Error("كان العدد أو القوس المتوقع مفقودًا.");
            }

            private double ParseNumber()
            {
                SkipWhitespace();
                int start = position;
                bool hasDigit = false;

                while (position < expression.Length && char.IsDigit(expression[position]))
                {
                    hasDigit = true;
                    position++;
                }

                if (position < expression.Length && expression[position] == '.')
                {
                    position++;
                    while (position < expression.Length && char.IsDigit(expression[position]))
                    {
                        hasDigit = true;
                        position++;
                    }
                }

                if (!hasDigit)
                {
                    throw Error("صيغة العدد غير صالحة.");
                }

                if (position < expression.Length && (expression[position] == 'e' || expression[position] == 'E'))
                {
                    int exponentStart = position++;
                    if (position < expression.Length && (expression[position] == '+' || expression[position] == '-'))
                    {
                        position++;
                    }

                    int exponentDigits = position;
                    while (position < expression.Length && char.IsDigit(expression[position]))
                    {
                        position++;
                    }

                    if (position == exponentDigits)
                    {
                        position = exponentStart;
                    }
                }

                string token = expression.Substring(start, position - start);
                double value;
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    || double.IsNaN(value)
                    || double.IsInfinity(value))
                {
                    throw Error("العدد خارج النطاق أو صيغته غير صالحة.");
                }

                return value;
            }

            private string ParseIdentifier()
            {
                SkipWhitespace();
                int start = position;
                while (position < expression.Length
                    && (char.IsLetter(expression[position])
                        || expression[position] == 'π'
                        || expression[position] == '√'
                        || expression[position] == '²'
                        || expression[position] == '³'))
                {
                    position++;
                }
                return expression.Substring(start, position - start);
            }

            private double ApplyUnary(string operation, double value)
            {
                double result;
                string error;
                if (!engine.TryApplyUnary(operation, value, out result, out error))
                {
                    throw Error(error);
                }
                return result;
            }

            private double CheckResult(double value)
            {
                if (double.IsNaN(value) || double.IsInfinity(value))
                {
                    throw Error("النتيجة خارج النطاق العددي المدعوم.");
                }
                return value;
            }

            private bool Consume(char expected)
            {
                SkipWhitespace();
                if (position < expression.Length && expression[position] == expected)
                {
                    position++;
                    return true;
                }
                return false;
            }

            private void Expect(char expected)
            {
                if (!Consume(expected))
                {
                    throw Error("القوس أو الرمز '" + expected + "' مفقود.");
                }
            }

            private void SkipWhitespace()
            {
                while (position < expression.Length && char.IsWhiteSpace(expression[position]))
                {
                    position++;
                }
            }

            private ExpressionException Error(string message)
            {
                return new ExpressionException(message);
            }
        }

        private sealed class ExpressionException : Exception
        {
            public ExpressionException(string message)
                : base(message)
            {
            }
        }
    }
}
