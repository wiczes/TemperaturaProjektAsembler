using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing.Imaging;
using LibraryCSharp;
using System.Diagnostics;

namespace Temperatura
{
    public partial class Form1 : Form
    {
        [DllImport(@"C:\Users\wikto\source\repos\Temperatura\x64\Release\JAAsm.dll")]
        static extern int MyProc1(IntPtr sourcePtr, IntPtr destPtr, int temperature, int pixelCount);

        private Bitmap originalImage = null;
        private TemperatureCS temperatureProcessor = new TemperatureCS();
        private enum ProcessingMode { CSharp, Assembly }
        private ProcessingMode currentMode = ProcessingMode.CSharp;

        public Form1()
        {
            InitializeComponent();
            trackBar1.Minimum = 1;
            trackBar1.Maximum = 64;
            trackBar1.Value = Environment.ProcessorCount;

            comboBox1.SelectedIndex = 0;

            label2.Text = $"Liczba w¹tków: {trackBar1.Value}";
            label3.Text = "Czas przetwarzania:\n0 ms\n0 µs";
            trackBar1.ValueChanged += (s, e) =>
            {
                label2.Text = $"Liczba w¹tków: {trackBar1.Value}";
            };
        }

        private void button1_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Pliki graficzne (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;
                originalImage = new Bitmap(filePath);
                pictureBoxImage.Image = new Bitmap(originalImage);

                trackBarTemperature.Value = 0;
                label1.Text = "Temperatura: 0";
                label3.Text = "Czas przetwarzania:\n0 ms\n0 µs";
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (pictureBoxImage.Image != null)
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Filter = "Pliki graficzne (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";
                saveFileDialog.DefaultExt = ".png";
                saveFileDialog.AddExtension = true;

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    pictureBoxImage.Image.Save(saveFileDialog.FileName);
                }
            }
            else
            {
                MessageBox.Show("Najpierw za³aduj obraz, aby go zapisaæ.");
            }
        }

        private void ProcessImageAsm(Bitmap originalImage, int temperature, int threadCount, out long processingTime, out long processingTimeUs)
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();

            BitmapData sourceData = originalImage.LockBits(
                new Rectangle(0, 0, originalImage.Width, originalImage.Height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb);

            Bitmap processedBitmap = new Bitmap(originalImage.Width, originalImage.Height, PixelFormat.Format32bppArgb);
            BitmapData resultData = processedBitmap.LockBits(
                new Rectangle(0, 0, processedBitmap.Width, processedBitmap.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);

            int pixelCount = originalImage.Width * originalImage.Height;
            int pixelsPerThread = pixelCount / threadCount;

            var tasks = new Task[threadCount];

            for (int i = 0; i < threadCount; i++)
            {
                int startPixel = i * pixelsPerThread;
                int endPixel = (i == threadCount - 1) ? pixelCount : startPixel + pixelsPerThread;
                int pixelsToProcess = endPixel - startPixel;

                tasks[i] = Task.Run(() =>
                {
                    Console.WriteLine($"Thread {Task.CurrentId} processing pixels {startPixel} to {endPixel}");
                    var threadStopwatch = Stopwatch.StartNew();

                    MyProc1(
                        IntPtr.Add(sourceData.Scan0, startPixel * 4),
                        IntPtr.Add(resultData.Scan0, startPixel * 4),
                        temperature,
                        pixelsToProcess
                    );

                    Console.WriteLine($"Thread {Task.CurrentId} finished in {threadStopwatch.ElapsedMilliseconds}ms");
                });
            }

            Task.WaitAll(tasks);

            originalImage.UnlockBits(sourceData);
            processedBitmap.UnlockBits(resultData);

            stopwatch.Stop();
            processingTime = stopwatch.ElapsedMilliseconds;
            processingTimeUs = (stopwatch.ElapsedTicks * 1_000_000) / Stopwatch.Frequency;

            if (pictureBoxImage.Image != null)
                pictureBoxImage.Image.Dispose();
            pictureBoxImage.Image = processedBitmap;
        }


        private void trackBarTemperature_Scroll(object sender, EventArgs e)
        {
            if (originalImage != null)
            {
                int temperature = trackBarTemperature.Value;
                long processingTime;
                long processingTimeUs;

                if (currentMode == ProcessingMode.CSharp)
                {
                    int threadCount = trackBar1.Value;
                    Bitmap adjustedImage = temperatureProcessor.AdjustTemperature(
                        originalImage,
                        temperature,
                        threadCount,
                        out processingTime,
                        out processingTimeUs
                    );
                    pictureBoxImage.Image = adjustedImage;
                }
                else
                {
                    int threadCount = trackBar1.Value;
                    ProcessImageAsm(originalImage, temperature, threadCount, out processingTime, out processingTimeUs);
                }

                label3.Text = $"Czas przetwarzania:\n{processingTime} ms\n{processingTimeUs} µs";
                label1.Text = $"Temperatura: {temperature}";
            }
        }


        private void trackBar1_Scroll(object sender, EventArgs e)
        {
            label2.Text = $"Liczba w¹tków: {trackBar1.Value}";

            if (originalImage != null)
            {
                trackBarTemperature_Scroll(sender, e);
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            currentMode = comboBox1.SelectedIndex == 0 ? ProcessingMode.CSharp : ProcessingMode.Assembly;



            if (originalImage != null)
            {
                trackBarTemperature_Scroll(sender, e);
            }
        }


        private void trackBar1_Scroll_1(object sender, EventArgs e)
        {
        }

        private void label2_Click(object sender, EventArgs e)
        {
        }

        private void label3_Click(object sender, EventArgs e)
        {
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
    }
}
