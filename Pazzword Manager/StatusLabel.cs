using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Pazzword_Manager
{
    internal class StatusLabel
    {
        Label label;
        Timer flashTimer = new Timer();

        internal void Init(Label statusLabel)
        {
            label = statusLabel;

            flashTimer.Interval = 250;
            flashTimer.Tick += new EventHandler(ResetStatusColor);
        }
        internal void StartTimer()
        {
            flashTimer.Start();
        }
        internal void Clear()
        {
            label.Text = string.Empty;
        }
        internal void Text(string message)
        {
            label.Text = message;
        }

        internal void FlashText(string text, bool error = false)
        {
            System.Diagnostics.Debug.WriteLine(text);

            if (error)
                label.BackColor = Color.DarkRed;
            else
                label.BackColor = Color.LightGreen;
                //label.BackColor = Color.White;
            Text(text);
            flashTimer.Start();
        }

        internal void NoFlashText(string text)
        {
            Text(text);
            label.BackColor = Color.White;
        }

        internal void ResetStatusColor(Object myObject, EventArgs eventArgs)
        {
            flashTimer.Stop();
            /*
            if (label.Text.Length == 0)
                label.BackColor = Color.Transparent;
            else
                label.BackColor = Color.LightGreen;
            */
            label.BackColor = Color.Transparent;
        }
        internal void ClearStatus()
        {
            Clear();
            label.BackColor = Color.Transparent;
        }
    }
}
