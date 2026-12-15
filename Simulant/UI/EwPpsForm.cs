using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Simulant.Simulation.Runtime.PlayerActions;

namespace Simulant.UI
{
    internal sealed class EwPpsForm : EwLayoutForm
    {
        internal EwPpsForm(Legacy658 state, Rectangle? initial, Action<uint, Rectangle> commit)
            : base(PpsId, state, initial, commit)
        {
            ClientSize = new Size(142, 32);
            Text = "6.58 · PPS";
            BackColor = Color.FromArgb(16, 18, 29);
            Opacity = .95;
        }

        protected override long KeyAppearance(double now)
        {
            lock (model) return editing ? -1 : (long)Math.Round(model.Pps * 100);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            if (DrawIfHidden(g)) return;
            decimal value;
            lock (model) value = model.Pps;
            g.ScaleTransform(Width / 142f, Height / 32f);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using (var small = new Font("Arial", 12, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var digits = new Font("Consolas", 21, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var right = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            using (var rim = new Pen(editing ? Color.Aquamarine : Color.FromArgb(70, 93, 109), editing ? 3 : 1))
            {
                g.DrawRectangle(rim, 1, 1, 139, 29);
                g.DrawString("PPS", small, Brushes.Aquamarine, 9, 9);
                g.DrawString(value.ToString("F2", CultureInfo.InvariantCulture), digits, Brushes.White,
                    new RectangleF(34, 0, 101, 32), right);
            }
        }
    }
}
