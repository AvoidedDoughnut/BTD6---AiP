using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Globalization;
using Windows.Media.Ocr;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Globalization;

class ReadNumbers
{
  static OcrEngine engine;
  static string Run(string value, int size, bool occluded, out double ms) {
    const int width = 240, height = 72;
    byte[] data = new byte[width*height*4];
    using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb)) {
      using (var g = Graphics.FromImage(bmp))
      using (var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
      using (var bg = new SolidBrush(Color.FromArgb(20,35,48))) {
        g.Clear(bg.Color);
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.DrawString(value, font, Brushes.White, 20, 10);
        if (occluded) g.FillRectangle(bg, 22, 12, 17, 54);
      }
      var bits = bmp.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
      Marshal.Copy(bits.Scan0,data,0,data.Length);
      bmp.UnlockBits(bits);
    }
    using(var image = SoftwareBitmap.CreateCopyFromBuffer(data.AsBuffer(), BitmapPixelFormat.Bgra8,width,height)) {
      var timer=Stopwatch.StartNew();
      var res = engine.RecognizeAsync(image).AsTask().GetAwaiter().GetResult();
      ms=timer.Elapsed.TotalMilliseconds;
      return res.Text.Trim();
    }
  }
  static void Main() {
    CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
    engine=OcrEngine.TryCreateFromLanguage(new Language("en-US"));
    if(engine==null) throw new Exception("en-US unavailable");
    string[] values="1 8 12 20 37 49 60 75 99 100 135 200 299 350 475 500 651 800 1000 1785 2000 3250 4500 9999 12345 67890 123456 100001 70501 8080".Split(' ');
    double ms; Run("987",32,false,out ms);
    using (var log = new StreamWriter("ocr-results.csv")) {
      log.WriteLine("condition,expected,read,ms");
      foreach (string condition in new[]{"normal","small","occluded"}) {
        int correct=0, wrongNumeric=0; var times = new List<double>();
        foreach (string value in values) {
          var result=Run(value,condition=="small"?16:32,condition=="occluded",out ms);
          times.Add(ms);
          if (result==value) correct++;
          else if (Regex.IsMatch(result,"^[0-9]+$")) {
            wrongNumeric++;
            if (wrongNumeric<=3) Console.WriteLine("{0} {1} read as {2}",condition,value,result);
          }
          log.WriteLine("{0},{1},\"{2}\",{3:F3}",condition,value,result.Replace("\"","\"\""),ms);
        }
        times.Sort();
        Console.WriteLine("{0} correct={1} of 30 validWrong={2} p50={3:F3}ms p95={4:F3}ms",condition,correct,wrongNumeric,times[14],times[28]);
      }
    }
  }
}
