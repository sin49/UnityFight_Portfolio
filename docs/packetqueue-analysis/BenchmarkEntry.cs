// Test executable only. Compiled with the production Server sources; never added to Server.csproj.
using System;
using System.IO;
using System.Reflection;
using ServerCore;

class BenchmarkEntry
{
    static void Main(string[] args)
    {
        if (Array.IndexOf(args, "--probe-jobqueue") >= 0)
        {
            var queue = new JobQueue();
            int afterException = 0;
            try { queue.Push(() => { throw new InvalidOperationException("probe"); }); }
            catch (InvalidOperationException) { }
            queue.Push(() => afterException++);
            if (afterException != 0) throw new Exception("Unexpected probe result");
            Console.WriteLine("CONFIRMED existing JobQueue stops draining after uncaught action exception");
            return;
        }
        // Same logging treatment in every variant: prevent console rendering from dominating results.
        Console.SetOut(TextWriter.Null);
        typeof(Program).GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Static)
            .Invoke(null, new object[] { args });
    }
}
