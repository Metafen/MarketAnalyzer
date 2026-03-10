using SkiaSharp;
using SkiaSharp.Views.Maui;
using MarketAnalyzer.Core.ViewsModels;
using System.Diagnostics;

namespace MarketAnalyzer.Core.Views
{
    public partial class MainPage : ContentPage
    {
        public MainPage(MainViewModel vm)
        {
            Debug.WriteLine($"BindingContext ustawiony na: {vm.GetType().Name}");
            InitializeComponent();
            BindingContext = vm;

            vm.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.FgNow))
                {
                    MainThread.BeginInvokeOnMainThread(() => {
                        canvasView.InvalidateSurface();
                    });
                }
            };
        }

        private void OnCanvasViewPaintSurface(object sender, SKPaintSurfaceEventArgs e)
        {
            SKImageInfo info = e.Info;
            SKCanvas canvas = e.Surface.Canvas;
            canvas.Clear(SKColor.Parse("#1D1932"));

            MainViewModel vm = BindingContext as MainViewModel;
            if (vm == null) return;

            SKColor dynamicColor = vm.StatusColor.ToSKColor();

            float.TryParse(vm.FgNow, out float val);

            float strokeWidth = 45f;
            float centerX = info.Width / 2;
            float centerY = info.Height / 2;
            float radius = (Math.Min(info.Width, info.Height) - strokeWidth) / 2 - 30;
            SKRect rect = new SKRect(centerX - radius, centerY - radius, centerX + radius, centerY + radius);

            using (SKPaint paint = new SKPaint())
            {
                paint.Style = SKPaintStyle.Stroke;
                paint.StrokeWidth = strokeWidth;
                paint.IsAntialias = true;

                paint.Shader = SKShader.CreateSweepGradient(
                    new SKPoint(centerX, centerY),
                    new SKColor[] { SKColors.Red, SKColors.Yellow, SKColors.Green },
                    new float[] { 0f, 0.25f, 0.5f });

                canvas.Save();
                canvas.RotateDegrees(180, centerX, centerY);
                canvas.DrawArc(rect, 0, 180, false, paint);
                canvas.Restore();
            }

            using (SKPaint textPaint = new SKPaint())
            {
                textPaint.Color = dynamicColor;
                textPaint.TextSize = 100;
                textPaint.IsAntialias = true;
                textPaint.FakeBoldText = true;
                textPaint.TextAlign = SKTextAlign.Center;
                canvas.DrawText(vm.FgNow, centerX, centerY + 35, textPaint);
            }

            float angleRad = (180 + val) * (float)Math.PI / 180f;
            float dotX = centerX + radius * (float)Math.Cos(angleRad);
            float dotY = centerY + radius * (float)Math.Sin(angleRad);

            using (SKPaint dotPaint = new SKPaint { Color = SKColors.White, IsAntialias = true })
            {
                canvas.DrawCircle(dotX, dotY, 18, dotPaint);
                dotPaint.Style = SKPaintStyle.Stroke;
                dotPaint.Color = SKColors.Black;
                dotPaint.StrokeWidth = 3;
                canvas.DrawCircle(dotX, dotY, 18, dotPaint);
            }
        }
    }
}