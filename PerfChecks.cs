using System;
using System.IO;

static class PerfChecks {
    internal static void Run(){
        if(WeatherPerformance.Recommend(12,true)!="Full motion" ||
           WeatherPerformance.Recommend(45,true)!="Eco" ||
           WeatherPerformance.Recommend(100,true)!="Still" ||
           WeatherPerformance.Recommend(12,false)!="Eco")
            throw new InvalidDataException("Adaptive graphics recommendations");
        double hd=WeatherPerformance.MeasureSoftware(1920,1080);
        double uhd=WeatherPerformance.MeasureSoftware(3840,2160);
        if(double.IsNaN(hd) || double.IsInfinity(hd) || hd<=0 ||
           double.IsNaN(uhd) || double.IsInfinity(uhd) || uhd<=0)
            throw new InvalidDataException("Native software benchmark");
        Directory.CreateDirectory("build");
        File.WriteAllLines("build/native.txt",new[]{
            "Software weather benchmark · full rain and fog",
            "1920 × 1080  ·  "+hd.ToString("0.0")+" ms/frame  ·  "+WeatherPerformance.Recommend(hd,false),
            "3840 × 2160  ·  "+uhd.ToString("0.0")+" ms/frame  ·  "+WeatherPerformance.Recommend(uhd,false)
        });
    }
}
