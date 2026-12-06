using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;

namespace RMPLAYER
{
    static class Integration
    {
        const string MutexName = @"Local\RMPlayer_SingleInstance";
        static readonly string PipeName = "RMPlayer_pipe_" + Environment.UserName;
        public static readonly Guid DropTargetClsid = new Guid("FF89866A-B71E-400B-86EE-07192E6A6CAD");

        static Mutex instanceMutex;
        static uint comCookie;
        static Action<List<string>> onFiles;
        static readonly List<string> pending = new List<string>();
        static readonly object pendingLock = new object();
        static System.Threading.Timer batchTimer;

        [StructLayout(LayoutKind.Sequential)]
        struct POINTL { public int x, y; }

        [ComImport, Guid("00000122-0000-0000-C000-000000000046"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDropTarget
        {
            [PreserveSig]
            int DragEnter(IDataObject d, int keys, POINTL pt, ref int effect);
            [PreserveSig]
            int DragOver(int keys, POINTL pt, ref int effect);
            [PreserveSig]
            int DragLeave();
            [PreserveSig]
            int Drop(IDataObject d, int keys, POINTL pt, ref int effect);
        }

        [ComImport, Guid("00000001-0000-0000-C000-000000000046"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IClassFactory
        {
            [PreserveSig]
            int CreateInstance([MarshalAs(UnmanagedType.IUnknown)] object outer,
                               ref Guid riid, out IntPtr obj);
            [PreserveSig]
            int LockServer(bool l);
        }

        class PlayerDropTarget : IDropTarget
        {
            public int DragEnter(IDataObject d, int keys, POINTL pt, ref int effect) { effect = 1; return 0; }
            public int DragOver(int keys, POINTL pt, ref int effect) { effect = 1; return 0; }
            public int DragLeave() { return 0; }

            public int Drop(IDataObject d, int keys, POINTL pt, ref int effect)
            {
                effect = 1;
                var data = new System.Windows.Forms.DataObject(d);
                string[] paths = data.GetData(System.Windows.Forms.DataFormats.FileDrop) as string[];
                if (paths != null && paths.Length > 0)
                {
                    ThreadPool.QueueUserWorkItem(delegate { onFiles(new List<string>(paths)); });
                }
                return 0;
            }
        }

        class DropTargetFactory : IClassFactory
        {
            public int CreateInstance(object outer, ref Guid riid, out IntPtr obj)
            {
                obj = IntPtr.Zero;
                if (outer != null) return unchecked((int)0x80040110); // CLASS_E_NOAGGREGATION
                IntPtr unk = Marshal.GetIUnknownForObject(new PlayerDropTarget());
                try { return Marshal.QueryInterface(unk, ref riid, out obj); }
                finally { Marshal.Release(unk); }
            }
            public int LockServer(bool l) { return 0; }
        }

        [DllImport("ole32.dll")]
        static extern int CoRegisterClassObject(ref Guid clsid,
            [MarshalAs(UnmanagedType.IUnknown)] object factory, uint ctx, uint flags, out uint cookie);
        [DllImport("ole32.dll")]
        static extern int CoRevokeClassObject(uint cookie);
        
        public static bool Start(string[] args, Action<List<string>> filesCallback)
        {
            bool createdNew;
            instanceMutex = new Mutex(true, MutexName, out createdNew);

            if (!createdNew)
            {
                if (args.Length > 0) SendToRunningInstance(args);
                return false;
            }

            onFiles = filesCallback;
            batchTimer = new System.Threading.Timer(OnBatchReady, null,
                                                    Timeout.Infinite, Timeout.Infinite);
            Thread server = new Thread(PipeServerLoop);
            server.IsBackground = true;
            server.Start();

            Guid clsid = DropTargetClsid;
            CoRegisterClassObject(ref clsid, new DropTargetFactory(), 4, 1, out comCookie);
            return true;
        }

        // Call on exit.
        public static void Stop()
        {
            if (comCookie != 0) CoRevokeClassObject(comCookie);
        }

        static void SendToRunningInstance(string[] args)
        {
            try
            {
                using (var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
                {
                    client.Connect(2000); // waits if the first instance is still starting
                    using (var w = new StreamWriter(client, new UTF8Encoding(false)))
                    {
                        foreach (string a in args)
                            w.WriteLine(Path.GetFullPath(a)); // full paths: working dir differs
                    }
                }
            }
            catch { }
        }

        static void PipeServerLoop()
        {
            while (true)
            {
                try
                {
                    using (var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1))
                    {
                        server.WaitForConnection();
                        var got = new List<string>();
                        using (var r = new StreamReader(server, Encoding.UTF8))
                        {
                            string line;
                            while ((line = r.ReadLine()) != null) got.Add(line);
                        }
                        lock (pendingLock)
                        {
                            pending.AddRange(got);
                            batchTimer.Change(250, Timeout.Infinite);
                        }
                    }
                }
                catch { Thread.Sleep(50); }
            }
        }

        static void OnBatchReady(object state)
        {
            List<string> batch;
            lock (pendingLock)
            {
                batch = new List<string>(pending);
                pending.Clear();
            }
            batch.Sort(StringComparer.OrdinalIgnoreCase);
            onFiles(batch);
        }

        
    }
}