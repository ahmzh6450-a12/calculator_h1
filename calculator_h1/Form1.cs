using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using calculator_h1.Core;
using calculator_h1.Controls;
using calculator_h1.UI;

namespace calculator_h1
{
    public partial class Form1 : Form
    {
        private const int StandardClientWidth = 400;
        private const int StandardClientHeight = 580;
        private const int ScientificClientWidth = 540;
        private const int ScientificClientHeight = 600;
        private const int HistoryPanelWidth = 270;
        private const int BottomWorkingAreaMargin = 24;
        private const int MinimumClientWidth = 360;
        private const int MinimumClientHeight = 520;

        private readonly ScientificEngine engine;
        private readonly List<HistoryEntry> history;
        private readonly CalculatorLayout calculatorLayout;
        private readonly Timer copyNotificationTimer;
        private System.Drawing.Font resultFont;
        private System.Drawing.Icon formIcon;
        private string expression;
        private string lastExpression;
        private bool isResultDisplayed;
        private bool isScientificMode;
        private bool isHistoryVisible;
        private CalculatorTheme currentTheme;

        public Form1()
        {
            InitializeComponent();
            LoadFormIcon();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DoubleBuffered = true;
            KeyPreview = true;

            engine = new ScientificEngine();
            history = new List<HistoryEntry>();
            expression = string.Empty;
            lastExpression = string.Empty;
            currentTheme = CalculatorTheme.Dark;

            calculatorLayout = new CalculatorLayout();
            calculatorLayout.Build(this);
            WireEvents();

            copyNotificationTimer = new Timer();
            copyNotificationTimer.Interval = 1200;
            copyNotificationTimer.Tick += CopyNotificationTimer_Tick;
            HandleCreated += Form1_HandleCreated;

            UpdateModeControls();
            UpdateAngleControl();
            UpdateMemoryControls();
            UpdateDisplay();
            ApplyTheme();
            Resize += Form1_Resize;
            AdjustResultFont();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ResizeWithinWorkingArea(true);
        }

        public ScientificEngine Engine
        {
            get { return engine; }
        }

        public IList<HistoryEntry> History
        {
            get { return history.AsReadOnly(); }
        }

        public bool IsScientificMode
        {
            get { return isScientificMode; }
        }

        public CalculatorTheme CurrentTheme
        {
            get { return currentTheme; }
        }

        public void ToggleMode()
        {
            isScientificMode = !isScientificMode;
            UpdateModeControls();
            ResizeForCurrentLayout();
        }

        public void ToggleTheme()
        {
            currentTheme = currentTheme == CalculatorTheme.Dark
                ? CalculatorTheme.Light
                : CalculatorTheme.Dark;
            ApplyTheme();
        }

        private void WireEvents()
        {
            calculatorLayout.ModeButton.Click += delegate { ToggleMode(); };
            calculatorLayout.AngleButton.Click += AngleButton_Click;
            calculatorLayout.ThemeButton.Click += delegate { ToggleTheme(); };
            calculatorLayout.HistoryButton.Click += HistoryButton_Click;
            calculatorLayout.CopyButton.Click += CopyButton_Click;
            calculatorLayout.ClearHistoryButton.Click += ClearHistoryButton_Click;
            calculatorLayout.HistoryList.SizeChanged += HistoryList_SizeChanged;

            calculatorLayout.StandardButtons["%"].Click += delegate { ApplyUnaryOperation("%"); };
            calculatorLayout.StandardButtons["CE"].Click += delegate { ClearEntry(); };
            calculatorLayout.StandardButtons["C"].Click += delegate { ClearAll(); };
            calculatorLayout.StandardButtons["←"].Click += delegate { DeleteLastCharacter(); };
            calculatorLayout.StandardButtons["1/x"].Click += delegate { ApplyUnaryOperation("1/x"); };
            calculatorLayout.StandardButtons["x²"].Click += delegate { ApplyUnaryOperation("x²"); };
            calculatorLayout.StandardButtons["√"].Click += delegate { ApplyUnaryOperation("√"); };
            calculatorLayout.StandardButtons["÷"].Click += delegate { SelectOperator('/'); };
            calculatorLayout.StandardButtons["×"].Click += delegate { SelectOperator('*'); };
            calculatorLayout.StandardButtons["−"].Click += delegate { SelectOperator('-'); };
            calculatorLayout.StandardButtons["+"].Click += delegate { SelectOperator('+'); };
            calculatorLayout.StandardButtons["±"].Click += delegate { ToggleSign(); };
            calculatorLayout.StandardButtons["."].Click += delegate { AppendDecimalPoint(); };
            calculatorLayout.StandardButtons["="].Click += delegate { Calculate(); };
            for (int digit = 0; digit <= 9; digit++)
            {
                string value = digit.ToString(CultureInfo.InvariantCulture);
                calculatorLayout.StandardButtons[value].Click += delegate { AppendInput(value); };
            }

            calculatorLayout.ScientificButtons["sin"].Click += delegate { ApplyUnaryOperation("sin"); };
            calculatorLayout.ScientificButtons["cos"].Click += delegate { ApplyUnaryOperation("cos"); };
            calculatorLayout.ScientificButtons["tan"].Click += delegate { ApplyUnaryOperation("tan"); };
            calculatorLayout.ScientificButtons["log"].Click += delegate { ApplyUnaryOperation("log"); };
            calculatorLayout.ScientificButtons["ln"].Click += delegate { ApplyUnaryOperation("ln"); };
            calculatorLayout.ScientificButtons["x³"].Click += delegate { ApplyUnaryOperation("x³"); };
            calculatorLayout.ScientificButtons["xʸ"].Click += delegate { AppendInput("^"); };
            calculatorLayout.ScientificButtons["10ˣ"].Click += delegate { ApplyUnaryOperation("10ˣ"); };
            calculatorLayout.ScientificButtons["n!"].Click += delegate { ApplyUnaryOperation("n!"); };
            calculatorLayout.ScientificButtons["|x|"].Click += delegate { ApplyUnaryOperation("|x|"); };
            calculatorLayout.ScientificButtons["π"].Click += delegate { AppendInput("π"); };
            calculatorLayout.ScientificButtons["e"].Click += delegate { AppendInput("e"); };
            calculatorLayout.ScientificButtons["("].Click += delegate { AppendInput("("); };
            calculatorLayout.ScientificButtons[")"].Click += delegate { AppendInput(")"); };

            calculatorLayout.MemoryButtons["MC"].Click += delegate { ClearMemory(); };
            calculatorLayout.MemoryButtons["MR"].Click += delegate { RecallMemory(); };
            calculatorLayout.MemoryButtons["M+"].Click += delegate { UpdateMemory(false); };
            calculatorLayout.MemoryButtons["M-"].Click += delegate { UpdateMemory(true); };
            calculatorLayout.MemoryButtons["MS"].Click += delegate { StoreMemory(); };

            KeyDown += Form1_KeyDown;
        }

        private void AppendInput(string input)
        {
            bool isOperator = IsBinaryOperator(input);
            if (isResultDisplayed)
            {
                expression = isOperator ? expression : string.Empty;
                isResultDisplayed = false;
                lastExpression = string.Empty;
            }

            if (isOperator && expression.Length > 0 && IsBinaryOperator(expression[expression.Length - 1]))
            {
                expression = expression.Substring(0, expression.Length - 1) + input;
            }
            else if (IsDigit(input) && expression == "0")
            {
                if (input != "0")
                {
                    expression = input;
                }
            }
            else
            {
                expression += input;
            }

            UpdateDisplay();
        }

        private void AppendDecimalPoint()
        {
            if (isResultDisplayed)
            {
                expression = string.Empty;
                lastExpression = string.Empty;
                isResultDisplayed = false;
            }

            int currentNumberStart = GetCurrentNumberStart(expression);
            string currentNumber = expression.Substring(currentNumberStart);
            if (currentNumber.Contains("."))
            {
                return;
            }

            if (EndsWithOperatorOrOpenParenthesis(expression))
            {
                expression += "0.";
            }
            else
            {
                expression += ".";
            }

            UpdateDisplay();
        }

        private void SelectOperator(char operation)
        {
            AppendInput(operation.ToString());
        }

        private void Calculate()
        {
            if (isResultDisplayed || string.IsNullOrWhiteSpace(expression))
            {
                return;
            }

            double result;
            string error;
            if (!engine.TryEvaluate(expression, out result, out error))
            {
                ShowError(error);
                return;
            }

            lastExpression = expression;
            AddHistory(expression, result);
            expression = engine.FormatResult(result);
            isResultDisplayed = true;
            UpdateDisplay();
        }

        private void ApplyUnaryOperation(string operation)
        {
            string sourceExpression = string.IsNullOrWhiteSpace(expression) ? "0" : expression;
            double value;
            string error;
            if (!engine.TryEvaluate(sourceExpression, out value, out error))
            {
                ShowError(error);
                return;
            }

            double result;
            if (!engine.TryApplyUnary(operation, value, out result, out error))
            {
                ShowError(error);
                return;
            }

            lastExpression = operation + "(" + sourceExpression + ")";
            AddHistory(lastExpression, result);
            expression = engine.FormatResult(result);
            isResultDisplayed = true;
            UpdateDisplay();
        }

        private void ToggleSign()
        {
            if (isResultDisplayed)
            {
                ApplyUnaryOperation("±");
                return;
            }

            int numberStart = GetCurrentNumberStart(expression);
            if (numberStart == expression.Length)
            {
                expression += "-0";
            }
            else if (expression[numberStart] == '-')
            {
                expression = expression.Remove(numberStart, 1);
            }
            else
            {
                expression = expression.Insert(numberStart, "-");
            }

            UpdateDisplay();
        }

        private void ClearEntry()
        {
            if (isResultDisplayed)
            {
                ClearAll();
                return;
            }

            if (expression.Length == 0)
            {
                UpdateDisplay();
                return;
            }

            if (EndsWithOperator(expression))
            {
                expression += "0";
            }
            else if (expression[expression.Length - 1] == ')')
            {
                expression = ReplaceLastGroupWithZero(expression);
            }
            else
            {
                int start = GetCurrentNumberStart(expression);
                expression = start < expression.Length
                    ? expression.Substring(0, start) + "0"
                    : "0";
            }

            UpdateDisplay();
        }

        private void ClearAll()
        {
            expression = string.Empty;
            lastExpression = string.Empty;
            isResultDisplayed = false;
            UpdateDisplay();
        }

        private void ShowError(string message)
        {
            MessageBox.Show(message, "Calculator", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ClearAll();
        }

        private void DeleteLastCharacter()
        {
            if (isResultDisplayed)
            {
                ClearAll();
                return;
            }

            if (expression.Length > 0)
            {
                expression = expression.Substring(0, expression.Length - 1);
            }
            UpdateDisplay();
        }

        private bool TryGetCurrentValue(out double value)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                value = 0;
                return true;
            }

            string error;
            if (engine.TryEvaluate(expression, out value, out error))
            {
                return true;
            }

            ShowError(error);
            return false;
        }

        private void StoreMemory()
        {
            double value;
            if (!TryGetCurrentValue(out value))
            {
                return;
            }

            string error;
            if (!engine.TryMemoryStore(value, out error))
            {
                ShowError(error);
                return;
            }
            UpdateMemoryControls();
        }

        private void UpdateMemory(bool subtract)
        {
            double value;
            if (!TryGetCurrentValue(out value))
            {
                return;
            }

            string error;
            bool success = subtract
                ? engine.TryMemorySubtract(value, out error)
                : engine.TryMemoryAdd(value, out error);
            if (!success)
            {
                ShowError(error);
                return;
            }
            UpdateMemoryControls();
        }

        private void RecallMemory()
        {
            if (!engine.HasMemoryValue)
            {
                return;
            }

            string value = engine.FormatResult(engine.MemoryRecall());
            if (isResultDisplayed)
            {
                expression = value;
            }
            else if (EndsWithOperator(expression))
            {
                expression += value;
            }
            else
            {
                int currentEntryStart = GetCurrentNumberStart(expression);
                expression = currentEntryStart < expression.Length
                    ? expression.Substring(0, currentEntryStart) + value
                    : value;
            }
            lastExpression = string.Empty;
            isResultDisplayed = false;
            UpdateDisplay();
        }

        private void ClearMemory()
        {
            engine.MemoryClear();
            UpdateMemoryControls();
        }

        private void UpdateModeControls()
        {
            calculatorLayout.ModeButton.Text = isScientificMode ? "Scientific" : "Standard";
            calculatorLayout.ModeButton.Tag = isScientificMode ? "toggle-active" : "top-button";
            calculatorLayout.ApplyScientificMode(isScientificMode);
            calculatorLayout.AngleButton.Visible = isScientificMode;
            ThemeManager.Apply(this, currentTheme);
        }

        private void UpdateAngleControl()
        {
            calculatorLayout.AngleButton.Text = engine.AngleMode == AngleUnit.Degrees ? "DEG" : "RAD";
            calculatorLayout.AngleButton.Tag = "toggle-active";
        }

        private void UpdateMemoryControls()
        {
            calculatorLayout.MemoryButtons["MC"].Enabled = engine.HasMemoryValue;
            calculatorLayout.MemoryButtons["MR"].Enabled = engine.HasMemoryValue;
        }

        private void ToggleAngleMode()
        {
            engine.AngleMode = engine.AngleMode == AngleUnit.Degrees
                ? AngleUnit.Radians
                : AngleUnit.Degrees;
            UpdateAngleControl();
            ThemeManager.Apply(this, currentTheme);
        }

        private void ToggleHistory()
        {
            isHistoryVisible = !isHistoryVisible;
            calculatorLayout.SetHistoryVisible(isHistoryVisible);
            calculatorLayout.HistoryButton.Text = isHistoryVisible ? "Hide history" : "History";
            calculatorLayout.HistoryButton.Tag = isHistoryVisible ? "toggle-active" : "top-button";
            ThemeManager.Apply(this, currentTheme);
            ResizeForCurrentLayout();
        }

        private void LoadFormIcon()
        {
            using (Stream iconStream = typeof(Form1).Assembly.GetManifestResourceStream(
                "calculator_h1.Assets.calculator.ico"))
            {
                if (iconStream == null)
                {
                    return;
                }

                using (System.Drawing.Icon resourceIcon = new System.Drawing.Icon(iconStream))
                {
                    formIcon = (System.Drawing.Icon)resourceIcon.Clone();
                }
            }

            Icon = formIcon;
        }

        private void ResizeForCurrentLayout()
        {
            ResizeWithinWorkingArea(false);
        }

        private void ResizeWithinWorkingArea(bool center)
        {
            int width = isScientificMode ? ScientificClientWidth : StandardClientWidth;
            int height = isScientificMode ? ScientificClientHeight : StandardClientHeight;
            if (isHistoryVisible)
            {
                width += HistoryPanelWidth;
            }

            ResizeWithinWorkingArea(new System.Drawing.Size(width, height), center);
        }

        private void ResizeWithinWorkingArea(System.Drawing.Size desiredClientSize, bool center)
        {
            System.Drawing.Rectangle workingArea = Screen.FromControl(this).WorkingArea;
            int availableWidth = Math.Max(1, workingArea.Width);
            int availableHeight = Math.Max(1, workingArea.Height - BottomWorkingAreaMargin);
            System.Drawing.Size minimumWindowSize = SizeFromClientSize(
                new System.Drawing.Size(MinimumClientWidth, MinimumClientHeight));

            MinimumSize = new System.Drawing.Size(
                Math.Min(minimumWindowSize.Width, availableWidth),
                Math.Min(minimumWindowSize.Height, availableHeight));
            MaximumSize = new System.Drawing.Size(availableWidth, availableHeight);

            System.Drawing.Size requestedWindowSize = SizeFromClientSize(desiredClientSize);
            requestedWindowSize.Width = Math.Min(requestedWindowSize.Width, availableWidth);
            requestedWindowSize.Height = Math.Min(requestedWindowSize.Height, availableHeight);
            Size = requestedWindowSize;

            int maximumX = workingArea.Right - Width;
            int maximumY = workingArea.Top + availableHeight - Height;
            int x = center
                ? workingArea.Left + (workingArea.Width - Width) / 2
                : Math.Max(workingArea.Left, Math.Min(Location.X, maximumX));
            int y = center
                ? workingArea.Top + (availableHeight - Height) / 2
                : Math.Max(workingArea.Top, Math.Min(Location.Y, maximumY));
            Location = new System.Drawing.Point(x, y);
        }

        private void ApplyTheme()
        {
            ThemeManager.Apply(this, currentTheme);
            calculatorLayout.ThemeButton.Text = currentTheme == CalculatorTheme.Dark ? "Light" : "Dark";
            UpdateModeControlsWithoutTheme();
            UpdateAngleControl();
            calculatorLayout.HistoryButton.Tag = isHistoryVisible ? "toggle-active" : "top-button";
            UpdateHistory();
        }

        private void UpdateModeControlsWithoutTheme()
        {
            calculatorLayout.ModeButton.Text = isScientificMode ? "Scientific" : "Standard";
            calculatorLayout.ModeButton.Tag = isScientificMode ? "toggle-active" : "top-button";
        }

        private void AddHistory(string sourceExpression, double result)
        {
            history.Add(new HistoryEntry(sourceExpression, result));
            UpdateHistory();
        }

        private void UpdateHistory()
        {
            if (calculatorLayout.HistoryList == null)
            {
                return;
            }

            calculatorLayout.HistoryList.SuspendLayout();
            while (calculatorLayout.HistoryList.Controls.Count > 0)
            {
                Control oldControl = calculatorLayout.HistoryList.Controls[0];
                calculatorLayout.HistoryList.Controls.RemoveAt(0);
                oldControl.Dispose();
            }
            if (history.Count == 0)
            {
                Label emptyLabel = new Label();
                emptyLabel.Text = "No calculations yet";
                emptyLabel.AutoSize = false;
                emptyLabel.Width = Math.Max(180, calculatorLayout.HistoryList.ClientSize.Width - 16);
                emptyLabel.Height = 44;
                emptyLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
                emptyLabel.Tag = "text-secondary";
                calculatorLayout.HistoryList.Controls.Add(emptyLabel);
            }
            else
            {
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    HistoryEntry entry = history[i];
                    RoundedButton item = new RoundedButton();
                    item.Text = FormatForDisplay(entry.Expression) + Environment.NewLine
                        + "= " + engine.FormatResult(entry.Result);
                    item.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
                    item.Width = Math.Max(180, calculatorLayout.HistoryList.ClientSize.Width - 22);
                    item.Height = 64;
                    item.Margin = new Padding(2, 2, 4, 4);
                    item.CornerRadius = 6;
                    item.Tag = "history-item";
                    item.AccessibleName = "Load result " + engine.FormatResult(entry.Result);
                    item.Click += delegate { LoadHistoryEntry(entry); };
                    calculatorLayout.HistoryList.Controls.Add(item);
                }
            }
            calculatorLayout.HistoryList.ResumeLayout(true);
            ThemeManager.Apply(this, currentTheme);
        }

        private void LoadHistoryEntry(HistoryEntry entry)
        {
            expression = engine.FormatResult(entry.Result);
            lastExpression = entry.Expression;
            isResultDisplayed = true;
            UpdateDisplay();
        }

        private void ClearHistory()
        {
            history.Clear();
            UpdateHistory();
        }

        private void CopyResult()
        {
            string value = isResultDisplayed || !string.IsNullOrWhiteSpace(expression)
                ? expression
                : "0";
            try
            {
                Clipboard.SetText(value);
                copyNotificationTimer.Stop();
                calculatorLayout.CopyButton.Text = "Copied";
                copyNotificationTimer.Start();
            }
            catch (ExternalException)
            {
                ShowError("تعذر نسخ النتيجة إلى الحافظة.");
            }
            catch (System.Threading.ThreadStateException)
            {
                ShowError("تعذر الوصول إلى الحافظة من هذا الخيط.");
            }
        }

        private void UpdateDisplay()
        {
            calculatorLayout.ResultLabel.Text = expression.Length == 0 ? "0" : expression;
            string activeExpression = isResultDisplayed ? lastExpression : expression;
            calculatorLayout.ExpressionLabel.Text = string.IsNullOrWhiteSpace(activeExpression)
                ? string.Empty
                : FormatForDisplay(activeExpression) + (isResultDisplayed ? " =" : string.Empty);
            AdjustResultFont();
        }

        private void AdjustResultFont()
        {
            if (calculatorLayout == null || calculatorLayout.ResultLabel == null)
            {
                return;
            }

            if (calculatorLayout.ResultLabel.Width <= 0
                || calculatorLayout.ResultLabel.ClientSize.Width <= 0)
            {
                return;
            }

            float fontSize = 34F;
            int availableWidth = calculatorLayout.ResultLabel.ClientSize.Width - 16;
            if (availableWidth <= 0)
            {
                return;
            }

            while (fontSize > 14F)
            {
                using (System.Drawing.Font candidate = new System.Drawing.Font(
                    "Segoe UI",
                    fontSize,
                    System.Drawing.FontStyle.Bold))
                {
                    if (TextRenderer.MeasureText(calculatorLayout.ResultLabel.Text, candidate).Width <= availableWidth)
                    {
                        break;
                    }
                }
                fontSize -= 1F;
            }

            System.Drawing.Font oldFont = calculatorLayout.ResultLabel.Font;
            System.Drawing.Font newFont = new System.Drawing.Font(
                "Segoe UI",
                fontSize,
                System.Drawing.FontStyle.Bold);
            calculatorLayout.ResultLabel.Font = newFont;
            resultFont = newFont;

            if (oldFont != null
                && !ReferenceEquals(oldFont, newFont)
                && !IsSystemFont(oldFont))
            {
                oldFont.Dispose();
            }
        }

        private bool IsSystemFont(System.Drawing.Font font)
        {
            return ReferenceEquals(font, Font)
                || ReferenceEquals(font, Control.DefaultFont)
                || ReferenceEquals(font, System.Drawing.SystemFonts.DefaultFont)
                || ReferenceEquals(font, System.Drawing.SystemFonts.MessageBoxFont)
                || ReferenceEquals(font, System.Drawing.SystemFonts.CaptionFont)
                || ReferenceEquals(font, System.Drawing.SystemFonts.MenuFont)
                || ReferenceEquals(font, System.Drawing.SystemFonts.SmallCaptionFont)
                || ReferenceEquals(font, System.Drawing.SystemFonts.StatusFont)
                || ReferenceEquals(font, System.Drawing.SystemFonts.IconTitleFont);
        }

        private static string FormatForDisplay(string value)
        {
            StringBuilder formatted = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                if (character == '+' || character == '-' || character == '*' || character == '/'
                    || character == '^' || character == '%')
                {
                    bool unarySign = (character == '+' || character == '-')
                        && (i == 0 || IsPreviousTokenUnaryBoundary(value, i));
                    char symbol = character == '*' ? '×'
                        : character == '/' ? '÷'
                        : character == '-' ? '−'
                        : character;

                    if (unarySign)
                    {
                        formatted.Append(symbol);
                    }
                    else
                    {
                        formatted.Append(' ').Append(symbol).Append(' ');
                    }
                }
                else
                {
                    formatted.Append(character);
                }
            }
            return formatted.ToString().Trim();
        }

        private static bool IsPreviousTokenUnaryBoundary(string value, int position)
        {
            int previous = position - 1;
            while (previous >= 0 && char.IsWhiteSpace(value[previous]))
            {
                previous--;
            }

            return previous < 0 || value[previous] == '(' || IsBinaryOperator(value[previous]);
        }

        private static bool IsDigit(string value)
        {
            return value.Length == 1 && char.IsDigit(value[0]);
        }

        private static bool IsBinaryOperator(char value)
        {
            return value == '+' || value == '-' || value == '*' || value == '/' || value == '%'
                || value == '^';
        }

        private static bool IsBinaryOperator(string value)
        {
            return value.Length == 1 && IsBinaryOperator(value[0]);
        }

        private static bool EndsWithOperator(string value)
        {
            return value.Length > 0 && IsBinaryOperator(value[value.Length - 1]);
        }

        private static bool EndsWithOperatorOrOpenParenthesis(string value)
        {
            return value.Length == 0 || EndsWithOperator(value) || value[value.Length - 1] == '(';
        }

        private static int GetCurrentNumberStart(string value)
        {
            int start = value.Length;
            while (start > 0 && (char.IsDigit(value[start - 1]) || value[start - 1] == '.'))
            {
                start--;
            }

            if (start > 0 && (value[start - 1] == '-' || value[start - 1] == '+')
                && (start == 1 || IsBinaryOperator(value[start - 2]) || value[start - 2] == '('))
            {
                start--;
            }
            return start;
        }

        private static string ReplaceLastGroupWithZero(string value)
        {
            int depth = 0;
            int openParenthesis = -1;
            for (int i = value.Length - 1; i >= 0; i--)
            {
                if (value[i] == ')')
                {
                    depth++;
                }
                else if (value[i] == '(')
                {
                    depth--;
                    if (depth == 0)
                    {
                        openParenthesis = i;
                        break;
                    }
                }
            }

            if (openParenthesis < 0)
            {
                return "0";
            }

            int start = openParenthesis;
            while (start > 0 && (char.IsLetter(value[start - 1]) || value[start - 1] == 'π'))
            {
                start--;
            }
            return value.Substring(0, start) + "0";
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (ProcessCalculatorKey(keyData))
            {
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (ProcessCalculatorKey(e.KeyData))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private bool ProcessCalculatorKey(Keys keyData)
        {
            Keys keyCode = keyData & Keys.KeyCode;
            bool shift = (keyData & Keys.Shift) == Keys.Shift;
            bool control = (keyData & Keys.Control) == Keys.Control;

            if (control && keyCode == Keys.C)
            {
                CopyResult();
                return true;
            }
            if (keyCode == Keys.Enter || keyCode == Keys.Space)
            {
                Calculate();
                return true;
            }

            string input = null;
            if (shift && keyCode == Keys.D9)
            {
                input = "(";
            }
            else if (shift && keyCode == Keys.D0)
            {
                input = ")";
            }
            else if (shift && keyCode == Keys.D8)
            {
                input = "*";
            }
            else if (shift && keyCode == Keys.D6)
            {
                input = "^";
            }
            else if (keyCode >= Keys.D0 && keyCode <= Keys.D9)
            {
                input = ((int)keyCode - (int)Keys.D0).ToString(CultureInfo.InvariantCulture);
            }
            else if (keyCode >= Keys.NumPad0 && keyCode <= Keys.NumPad9)
            {
                input = ((int)keyCode - (int)Keys.NumPad0).ToString(CultureInfo.InvariantCulture);
            }
            else if (keyCode == Keys.Add || (keyCode == Keys.Oemplus && shift))
            {
                input = "+";
            }
            else if (keyCode == Keys.Subtract || keyCode == Keys.OemMinus)
            {
                input = "-";
            }
            else if (keyCode == Keys.Multiply)
            {
                input = "*";
            }
            else if (keyCode == Keys.Divide || keyCode == Keys.OemQuestion)
            {
                input = "/";
            }
            else if (keyCode == Keys.Decimal || keyCode == Keys.OemPeriod)
            {
                AppendDecimalPoint();
                return true;
            }
            else if (keyCode == Keys.Back)
            {
                DeleteLastCharacter();
                return true;
            }
            else if (keyCode == Keys.Escape)
            {
                ClearAll();
                return true;
            }
            else if (keyCode == Keys.OemOpenBrackets)
            {
                input = "(";
            }
            else if (keyCode == Keys.OemCloseBrackets)
            {
                input = ")";
            }

            if (input != null)
            {
                AppendInput(input);
                return true;
            }

            return false;
        }

        private void AngleButton_Click(object sender, EventArgs e)
        {
            ToggleAngleMode();
        }

        private void HistoryButton_Click(object sender, EventArgs e)
        {
            ToggleHistory();
        }

        private void ClearHistoryButton_Click(object sender, EventArgs e)
        {
            ClearHistory();
        }

        private void CopyButton_Click(object sender, EventArgs e)
        {
            CopyResult();
        }

        private void CopyNotificationTimer_Tick(object sender, EventArgs e)
        {
            copyNotificationTimer.Stop();
            calculatorLayout.CopyButton.Text = "Copy";
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            AdjustResultFont();
        }

        private void Form1_HandleCreated(object sender, EventArgs e)
        {
            ThemeManager.ApplyTitleBarTheme(this, currentTheme);
        }

        private void HistoryList_SizeChanged(object sender, EventArgs e)
        {
            int width = Math.Max(180, calculatorLayout.HistoryList.ClientSize.Width - 22);
            foreach (Control control in calculatorLayout.HistoryList.Controls)
            {
                RoundedButton item = control as RoundedButton;
                if (item != null && item.Tag as string == "history-item")
                {
                    item.Width = width;
                }
                else if (control is Label)
                {
                    control.Width = Math.Max(180, calculatorLayout.HistoryList.ClientSize.Width - 16);
                }
            }
        }
    }
}
