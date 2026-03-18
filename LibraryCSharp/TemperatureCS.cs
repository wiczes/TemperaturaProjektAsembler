using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace LibraryCSharp
{
    public class TemperatureCS
    {
        public Bitmap AdjustTemperature(Bitmap originalImage, int temperature, int threadCount, out long processingTime, out long processingTimeUs)
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();

            Bitmap processedBitmap = new Bitmap(originalImage.Width, originalImage.Height,
                PixelFormat.Format32bppArgb);

            BitmapData sourceData = originalImage.LockBits(
                new Rectangle(0, 0, originalImage.Width, originalImage.Height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb);

            BitmapData resultData = processedBitmap.LockBits(
                new Rectangle(0, 0, processedBitmap.Width, processedBitmap.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);

            int bytesPerPixel = 4;
            int heightInPixels = sourceData.Height;
            int widthInBytes = sourceData.Width * bytesPerPixel;

            IntPtr sourcePtr = sourceData.Scan0;
            IntPtr resultPtr = resultData.Scan0;

            int bytes = sourceData.Stride * sourceData.Height;
            byte[] sourcePixels = new byte[bytes];
            byte[] resultPixels = new byte[bytes];

            Marshal.Copy(sourcePtr, sourcePixels, 0, bytes);

            int rowsPerThread = heightInPixels / threadCount;
            var tasks = new Task[threadCount];

            for (int i = 0; i < threadCount; i++)
            {
                int startY = i * rowsPerThread;
                int endY = (i == threadCount - 1)
                    ? heightInPixels
                    : startY + rowsPerThread;

                tasks[i] = Task.Run(() =>
                {
                    ProcessImageRange(
                        sourcePixels,
                        resultPixels,
                        startY,
                        endY,
                        sourceData.Stride,
                        temperature);
                });
            }

            Task.WaitAll(tasks);

            Marshal.Copy(resultPixels, 0, resultPtr, bytes);

            originalImage.UnlockBits(sourceData);
            processedBitmap.UnlockBits(resultData);

            stopwatch.Stop();
            processingTime = stopwatch.ElapsedMilliseconds;
            processingTimeUs = (stopwatch.ElapsedTicks * 1_000_000) / Stopwatch.Frequency;
            return processedBitmap;
        }

        private void ProcessImageRange(byte[] sourcePixels, byte[] resultPixels,
            int startY, int endY, int stride, int temperature)
        {
            for (int y = startY; y < endY; y++)
            {
                int currentLine = y * stride;

                for (int x = 0; x < stride; x += 4)
                {
                    int currentPixel = currentLine + x;

                    byte b = sourcePixels[currentPixel];
                    byte g = sourcePixels[currentPixel + 1];
                    byte r = sourcePixels[currentPixel + 2];
                    byte a = sourcePixels[currentPixel + 3];

                    int newR = Math.Min(255, Math.Max(0, r + temperature));
                    int newB = Math.Min(255, Math.Max(0, b - temperature));

                    resultPixels[currentPixel] = (byte)newB;
                    resultPixels[currentPixel + 1] = g;
                    resultPixels[currentPixel + 2] = (byte)newR;
                    resultPixels[currentPixel + 3] = a;
                }
            }
        }
    }
}