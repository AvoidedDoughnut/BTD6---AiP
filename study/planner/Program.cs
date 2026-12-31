using AiP;
using System.IO.Pipes;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) {
    RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
};
var sample = JsonSerializer.Deserialize<Scenario>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "example.json")), json)!;
var trials = new [] { sample.Observe("upgrade-center", false), sample.Observe("place-west", true) };
var bulk = Enumerable.Range(0,9998).Select(i => trials[0] with {State = sample.State with { Cash = 510 + i }}).Concat(trials).ToArray();
string Pick(Scenario s, IEnumerable<Trial> history) => s.Evaluate(history).FirstOrDefault(e => e.Blocked is null)?.Option.Id ?? "hold";
if (args is ["peer", var name]) {
    using var peer = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.CurrentUserOnly);
    peer.Connect(5000);
    using var r = new BinaryReader(peer);
    using var w = new BinaryWriter(peer);
    for (;;) {
        int seq = r.ReadInt32();
        if (seq<0) return;
        var test = JsonSerializer.Deserialize<Scenario>(r.ReadString(),json)!;
        w.Write(seq);
        w.Write(Pick(test,trials));
        w.Flush();
    }
}
void Time(string name, int warmup, int n, Func<int,string> action) {
    var times = new double[n];
    for(int i=-warmup;i<n;i++) {
        var t=Stopwatch.GetTimestamp();
        var answer=action(i+warmup);
        var elapsed=Stopwatch.GetElapsedTime(t).TotalMicroseconds;
        if (answer!="place-west") throw new Exception("unexpected answer "+answer);
        if (i>=0) times[i]=elapsed;
    }
    Array.Sort(times);
    Console.WriteLine($"{name} warm={warmup}, n={n}, median={times[(n-1)/2]:F2} us, p95={times[(int)Math.Ceiling(.95*n)-1]:F2} us, max={times[^1]:F2} us");
}
Console.WriteLine($"runtime={Environment.Version}, message={JsonSerializer.SerializeToUtf8Bytes(sample,json).Length} bytes");
Console.WriteLine($"exact={Pick(sample,trials)} newCash={Pick(sample with {State=sample.State with {Cash=501}},trials)}");
var invalid = sample with { Options = sample.Options.Select(o=>o.Id=="place-east" ? o with { Verified=true }:o).ToArray() };
Console.WriteLine($"unverified={Pick(sample,[])} mistakenly marked verified={Pick(invalid,[])}");
Time("in process, two",200,2000,_=>Pick(sample,trials));
string id="aip-bench-"+Guid.NewGuid().ToString("N");
using var server = new NamedPipeServerStream(id,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.CurrentUserOnly | PipeOptions.Asynchronous);
using var child = Process.Start(new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,RedirectStandardError=true,CreateNoWindow=true,ArgumentList={"peer",id}})!;
var wait=server.WaitForConnectionAsync();
if(Task.WaitAny([wait,child.WaitForExitAsync()],10000) != 0) {
    if(child.HasExited) Console.WriteLine("Child exit="+child.ExitCode+" "+child.StandardError.ReadToEnd());
    throw new TimeoutException();
}
wait.GetAwaiter().GetResult();
using var rd= new BinaryReader(server);
using var wr= new BinaryWriter(server);
Time("two processes, two",200,2000,i=>{
    wr.Write(i);
    wr.Write(JsonSerializer.Serialize(sample,json));
    wr.Flush();
    if(rd.ReadInt32()!=i) throw new Exception("order");
    return rd.ReadString();
});
wr.Write(-1); wr.Flush();
if(!child.WaitForExit(5000) || child.ExitCode!=0) throw new Exception("peer exit");
Time("in process, 10k",20,200,_=>Pick(sample,bulk));
string log=Path.GetRandomFileName()+".jsonl";
try {
    File.WriteAllLines(log,bulk.Select(t=>JsonSerializer.Serialize(t,json)));
    Time("read JSONL and plan, 10k",10,100,_=>Pick(sample,File.ReadLines(log).Select(t=>JsonSerializer.Deserialize<Trial>(t,json)!)));
} finally {File.Delete(log);}
