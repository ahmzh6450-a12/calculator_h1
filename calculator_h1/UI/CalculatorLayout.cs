using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using calculator_h1.Controls;

namespace calculator_h1.UI
{
    public sealed class CalculatorLayout
    {
        public TableLayoutPanel Root { get; private set; }
        public Panel MainPanel { get; private set; }
        public Panel HistoryPanel { get; private set; }
        public FlowLayoutPanel HistoryList { get; private set; }
        public Label ExpressionLabel { get; private set; }
        public Label ResultLabel { get; private set; }
        public RoundedButton ModeButton { get; private set; }
        public RoundedButton AngleButton { get; private set; }
        public RoundedButton ThemeButton { get; private set; }
        public RoundedButton HistoryButton { get; private set; }
        public RoundedButton CopyButton { get; private set; }
        public RoundedButton ClearHistoryButton { get; private set; }
        public Dictionary<string, RoundedButton> StandardButtons { get; private set; }
        public Dictionary<string, RoundedButton> ScientificButtons { get; private set; }
        public Dictionary<string, RoundedButton> MemoryButtons { get; private set; }
        public TableLayoutPanel ScientificGrid { get; private set; }
        public TableLayoutPanel StandardGrid { get; private set; }
        public TableLayoutPanel KeypadHost { get; private set; }

        private readonly TableLayoutPanel memoryBar;

        public CalculatorLayout()
        {
            StandardButtons = new Dictionary<string, RoundedButton>();
            ScientificButtons = new Dictionary<string, RoundedButton>();
            MemoryButtons = new Dictionary<string, RoundedButton>();
            memoryBar = new TableLayoutPanel();
        }

        public void Build(Form form)
        {
            Root = new TableLayoutPanel();
            Root.Name = "rootLayout";
            Root.Dock = DockStyle.Fill;
            Root.Padding = new Padding(12);
            Root.Margin = Padding.Empty;
            Root.ColumnCount = 2;
            Root.RowCount = 2;
            Root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            Root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0F));
            Root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            Root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Root.Tag = "surface";
            form.Controls.Add(Root);

            Control topBar = BuildTopBar();
            Root.Controls.Add(topBar, 0, 0);
            Root.SetColumnSpan(topBar, 2);

            MainPanel = BuildMainPanel();
            Root.Controls.Add(MainPanel, 0, 1);

            HistoryPanel = BuildHistoryPanel();
            HistoryPanel.Visible = false;
            Root.Controls.Add(HistoryPanel, 1, 1);

            ApplyScientificMode(false);
            SetHistoryVisible(false);
        }

        public void ApplyScientificMode(bool enabled)
        {
            AngleButton.Visible = enabled;
            ScientificGrid.Visible = enabled;
            KeypadHost.SuspendLayout();
            if (enabled)
            {
                KeypadHost.SetColumnSpan(StandardGrid, 1);
                KeypadHost.SetColumn(ScientificGrid, 0);
                KeypadHost.SetColumn(StandardGrid, 1);
                KeypadHost.ColumnStyles[0].SizeType = SizeType.Percent;
                KeypadHost.ColumnStyles[0].Width = 38F;
                KeypadHost.ColumnStyles[1].SizeType = SizeType.Percent;
                KeypadHost.ColumnStyles[1].Width = 62F;
            }
            else
            {
                KeypadHost.SetColumn(StandardGrid, 0);
                KeypadHost.SetColumnSpan(StandardGrid, 2);
                KeypadHost.ColumnStyles[0].SizeType = SizeType.Percent;
                KeypadHost.ColumnStyles[0].Width = 50F;
                KeypadHost.ColumnStyles[1].SizeType = SizeType.Percent;
                KeypadHost.ColumnStyles[1].Width = 50F;
            }
            KeypadHost.ResumeLayout(true);
        }

        public void SetHistoryVisible(bool visible)
        {
            HistoryPanel.Visible = visible;
            Root.ColumnStyles[0].SizeType = SizeType.Percent;
            Root.ColumnStyles[0].Width = 100F;
            Root.ColumnStyles[1].SizeType = SizeType.Absolute;
            Root.ColumnStyles[1].Width = visible ? 270F : 0F;
            Root.PerformLayout();
        }

        private Control BuildTopBar()
        {
            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.WrapContents = false;
            bar.FlowDirection = FlowDirection.LeftToRight;
            bar.Margin = Padding.Empty;
            bar.Padding = new Padding(0, 2, 0, 2);
            bar.BackColor = Color.Transparent;

            ModeButton = CreateButton("Standard", "top-button", 98, 36);
            AngleButton = CreateButton("DEG", "top-button", 58, 36);
            ThemeButton = CreateButton("Light", "top-button", 64, 36);
            HistoryButton = CreateButton("History", "top-button", 74, 36);
            CopyButton = CreateButton("Copy", "top-button", 64, 36);

            bar.Controls.Add(ModeButton);
            bar.Controls.Add(AngleButton);
            bar.Controls.Add(ThemeButton);
            bar.Controls.Add(HistoryButton);
            bar.Controls.Add(CopyButton);
            return bar;
        }

        private Panel BuildMainPanel()
        {
            TableLayoutPanel main = new TableLayoutPanel();
            main.Dock = DockStyle.Fill;
            main.Margin = Padding.Empty;
            main.Padding = Padding.Empty;
            main.ColumnCount = 1;
            main.RowCount = 3;
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 122F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            main.Tag = "surface";

            Control display = BuildDisplay();
            main.Controls.Add(display, 0, 0);

            BuildMemoryBar();
            main.Controls.Add(memoryBar, 0, 1);

            BuildKeypad();
            main.Controls.Add(KeypadHost, 0, 2);
            return main;
        }

        private Control BuildDisplay()
        {
            TableLayoutPanel display = new TableLayoutPanel();
            display.Dock = DockStyle.Fill;
            display.Margin = new Padding(0, 0, 0, 4);
            display.Padding = new Padding(8, 8, 10, 4);
            display.ColumnCount = 1;
            display.RowCount = 2;
            display.RowStyles.Add(new RowStyle(SizeType.Percent, 36F));
            display.RowStyles.Add(new RowStyle(SizeType.Percent, 64F));
            display.Tag = "display";

            ExpressionLabel = new Label();
            ExpressionLabel.Name = "expressionLabel";
            ExpressionLabel.Dock = DockStyle.Fill;
            ExpressionLabel.TextAlign = ContentAlignment.MiddleRight;
            ExpressionLabel.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            ExpressionLabel.AutoEllipsis = true;
            ExpressionLabel.Tag = "text-secondary";
            display.Controls.Add(ExpressionLabel, 0, 0);

            ResultLabel = new Label();
            ResultLabel.Name = "resultLabel";
            ResultLabel.Dock = DockStyle.Fill;
            ResultLabel.Text = "0";
            ResultLabel.TextAlign = ContentAlignment.MiddleRight;
            ResultLabel.Font = new Font("Segoe UI", 34F, FontStyle.Bold);
            ResultLabel.AutoEllipsis = true;
            ResultLabel.Tag = "text-primary";
            display.Controls.Add(ResultLabel, 0, 1);
            return display;
        }

        private void BuildMemoryBar()
        {
            memoryBar.Name = "memoryBar";
            memoryBar.Dock = DockStyle.Fill;
            memoryBar.Margin = new Padding(0, 0, 0, 3);
            memoryBar.Padding = Padding.Empty;
            memoryBar.ColumnCount = 5;
            memoryBar.RowCount = 1;
            memoryBar.Tag = "surface";

            string[] names = { "MC", "MR", "M+", "M-", "MS" };
            foreach (string name in names)
            {
                memoryBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
                RoundedButton button = CreateButton(name, "memory-button", 0, 32);
                button.Margin = new Padding(2, 1, 2, 1);
                button.Enabled = name != "MC" && name != "MR";
                MemoryButtons.Add(name, button);
                memoryBar.Controls.Add(button, memoryBar.Controls.Count, 0);
            }
        }

        private void BuildKeypad()
        {
            KeypadHost = new TableLayoutPanel();
            KeypadHost.Name = "keypadHost";
            KeypadHost.Dock = DockStyle.Fill;
            KeypadHost.Margin = Padding.Empty;
            KeypadHost.Padding = Padding.Empty;
            KeypadHost.ColumnCount = 2;
            KeypadHost.RowCount = 1;
            KeypadHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            KeypadHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            KeypadHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            KeypadHost.Tag = "surface";

            ScientificGrid = CreateGrid(2, 7, "scientificGrid");
            string[,] scientificKeys =
            {
                { "sin", "cos" },
                { "tan", "log" },
                { "ln", "x³" },
                { "xʸ", "10ˣ" },
                { "n!", "|x|" },
                { "π", "e" },
                { "(", ")" }
            };
            for (int row = 0; row < scientificKeys.GetLength(0); row++)
            {
                for (int column = 0; column < scientificKeys.GetLength(1); column++)
                {
                    string key = scientificKeys[row, column];
                    string role = key == "(" || key == ")" ? "operator" : "function";
                    RoundedButton button = CreateButton(key, role, 0, 0);
                    ScientificButtons.Add(key, button);
                    ScientificGrid.Controls.Add(button, column, row);
                }
            }

            StandardGrid = CreateGrid(4, 6, "standardGrid");
            string[,] standardKeys =
            {
                { "%", "CE", "C", "←" },
                { "1/x", "x²", "√", "÷" },
                { "7", "8", "9", "×" },
                { "4", "5", "6", "−" },
                { "1", "2", "3", "+" },
                { "±", "0", ".", "=" }
            };
            for (int row = 0; row < standardKeys.GetLength(0); row++)
            {
                for (int column = 0; column < standardKeys.GetLength(1); column++)
                {
                    string key = standardKeys[row, column];
                    string role = IsNumberKey(key) || key == "." || key == "±"
                        ? "number"
                        : key == "="
                            ? "equals"
                            : IsArithmeticOperator(key) ? "operator" : "function";
                    RoundedButton button = CreateButton(key, role, 0, 0);
                    StandardButtons.Add(key, button);
                    StandardGrid.Controls.Add(button, column, row);
                }
            }

            KeypadHost.Controls.Add(ScientificGrid, 0, 0);
            KeypadHost.Controls.Add(StandardGrid, 0, 0);
        }

        private Panel BuildHistoryPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Name = "historyPanel";
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(10, 0, 0, 0);
            panel.Padding = new Padding(10, 6, 6, 6);
            panel.ColumnCount = 1;
            panel.RowCount = 3;
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.Tag = "history-surface";

            Label title = new Label();
            title.Text = "History";
            title.Dock = DockStyle.Fill;
            title.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            title.TextAlign = ContentAlignment.MiddleLeft;
            panel.Controls.Add(title, 0, 0);

            ClearHistoryButton = CreateButton("Clear history", "top-button", 0, 34);
            ClearHistoryButton.Dock = DockStyle.Fill;
            panel.Controls.Add(ClearHistoryButton, 0, 1);

            HistoryList = new FlowLayoutPanel();
            HistoryList.Name = "historyList";
            HistoryList.Dock = DockStyle.Fill;
            HistoryList.FlowDirection = FlowDirection.TopDown;
            HistoryList.WrapContents = false;
            HistoryList.AutoScroll = true;
            HistoryList.Margin = Padding.Empty;
            HistoryList.Padding = new Padding(0, 6, 4, 0);
            HistoryList.Tag = "history-surface";
            panel.Controls.Add(HistoryList, 0, 2);
            return panel;
        }

        private static TableLayoutPanel CreateGrid(int columns, int rows, string name)
        {
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Name = name;
            grid.Dock = DockStyle.Fill;
            grid.Margin = Padding.Empty;
            grid.Padding = Padding.Empty;
            grid.ColumnCount = columns;
            grid.RowCount = rows;
            grid.Tag = "surface";

            for (int column = 0; column < columns; column++)
            {
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
            }
            for (int row = 0; row < rows; row++)
            {
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / rows));
            }
            return grid;
        }

        private static RoundedButton CreateButton(string text, string role, int width, int height)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.Tag = role;
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(3);
            button.MinimumSize = new Size(width == 0 ? 0 : width, height == 0 ? 0 : height);
            button.AccessibleName = text;
            button.CornerRadius = 8;
            if (role == "number")
            {
                button.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            }
            else if (role == "operator" || role == "equals")
            {
                button.Font = new Font("Segoe UI", 17F, FontStyle.Regular);
            }
            else
            {
                button.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            }
            button.Margin = role == "top-button"
                ? new Padding(5, 3, 5, 3)
                : new Padding(3);
            return button;
        }

        private static bool IsArithmeticOperator(string key)
        {
            return key == "+" || key == "−" || key == "×" || key == "÷";
        }

        private static bool IsNumberKey(string key)
        {
            return key.Length == 1 && key[0] >= '0' && key[0] <= '9';
        }
    }
}
