namespace calculator_h1
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private bool resourcesDisposed;

        protected override void Dispose(bool disposing)
        {
            if (disposing && !resourcesDisposed)
            {
                resourcesDisposed = true;
                if (copyNotificationTimer != null)
                {
                    copyNotificationTimer.Stop();
                    copyNotificationTimer.Dispose();
                }
                if (resultFont != null)
                {
                    resultFont.Dispose();
                }
                if (formIcon != null)
                {
                    formIcon.Dispose();
                    formIcon = null;
                }
                if (components != null)
                {
                    components.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            BackColor = System.Drawing.Color.FromArgb(32, 32, 32);
            ClientSize = new System.Drawing.Size(400, 580);
            MinimumSize = new System.Drawing.Size(360, 520);
            Name = "Form1";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "Calculator";
            ResumeLayout(false);
        }
    }
}
