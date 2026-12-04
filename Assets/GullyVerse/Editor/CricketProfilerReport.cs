using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditorInternal;

namespace GullyVerse.Editor
{
    public static class CricketProfilerReport
    {
        private const string CricketIK = "GullyVerse.Cricket.HumanoidIK";
        private const string Ball = "GullyVerse.Cricket.BallSimulation";

        public static void Read()
        {
            string input = Argument("-cricketProfileInput");
            string output = Argument("-cricketProfileOutput");
            ProfilerDriver.LoadProfile(input,false);
            var totals = new Dictionary<string,List<double>>();
            int sampled = 0;
            for (int frame = ProfilerDriver.firstFrameIndex; frame <= ProfilerDriver.lastFrameIndex; frame++)
            {
                using var data = ProfilerDriver.GetRawFrameDataView(frame,0);
                if (!data.valid)
                    continue;
                var frameTimes = new Dictionary<string,double>();
                var names = new Dictionary<int,string>();
                for (int sample = 0; sample < data.sampleCount; sample++)
                {
                    int marker = data.GetSampleMarkerId(sample);
                    if (!names.TryGetValue(marker,out string label))
                    {
                        label = data.GetSampleName(sample);
                        names[marker] = label;
                    }
                    if (!Relevant(label))
                        continue;
                    frameTimes.TryGetValue(label,out double previous);
                    frameTimes[label] = previous + data.GetSampleTimeMs(sample);
                }
                if (!frameTimes.ContainsKey(Ball) || !frameTimes.ContainsKey(CricketIK))
                    continue;
                sampled++;
                foreach (var pair in frameTimes)
                {
                    if (!totals.TryGetValue(pair.Key,out var values))
                        totals[pair.Key] = values = new List<double>();
                    values.Add(pair.Value);
                }
            }
            if (sampled == 0)
                throw new InvalidOperationException("Profiler trace has no cricket frames with both simulation and pose markers.");
            using var report = File.CreateText(output);
            report.WriteLine($"Live cricket profiler frames with both gameplay markers: {sampled}");
            report.WriteLine("Main-thread markers. Times include children of each marker. Parent and child figures can overlap.");
            report.WriteLine("Marker,Frames containing marker,Mean milliseconds per cricket frame,P95 milliseconds when present");
            foreach (var item in totals.OrderByDescending(pair => pair.Value.Sum()))
            {
                item.Value.Sort();
                int percentile = Math.Max(0,(int)Math.Ceiling(item.Value.Count*.95)-1);
                report.WriteLine(FormattableString.Invariant(
                    $"\"{item.Key}\",{item.Value.Count},{item.Value.Sum()/sampled:F5},{item.Value[percentile]:F5}"));
            }
        }

        private static bool Relevant(string marker)
        {
            return marker == CricketIK || marker == Ball ||
                marker.IndexOf("animator", StringComparison.OrdinalIgnoreCase) >= 0 ||
                marker.IndexOf("animation", StringComparison.OrdinalIgnoreCase) >= 0 ||
                marker.IndexOf("physics", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string Argument(string option)
        {
            string[] values = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(values,option);
            if (index < 0 || index + 1 >= values.Length)
                throw new ArgumentException($"Missing {option}");
            return values[index+1];
        }
    }
}
