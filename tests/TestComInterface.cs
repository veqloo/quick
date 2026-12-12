using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace VeqloTest
{
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown),
     Guid("a08ce4d0-fa25-44ab-b57c-c7b1c323e0b9")]
    public interface IExplorerCommand
    {
        [PreserveSig]
        int GetTitle(IntPtr psiItemArray, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
        [PreserveSig]
        int GetIcon(IntPtr psiItemArray, [MarshalAs(UnmanagedType.LPWStr)] out string ppszIcon);
        [PreserveSig]
        int GetToolTip(IntPtr psiItemArray, [MarshalAs(UnmanagedType.LPWStr)] out string ppszInfoTip);
        [PreserveSig]
        int GetCanonicalName(out Guid pguidCommandName);
        [PreserveSig]
        int GetState(IntPtr psiItemArray, bool fOkToBeSlow, out int pCmdState);
        [PreserveSig]
        int Invoke(IntPtr psiItemArray, IntPtr pbc);
        [PreserveSig]
        int GetFlags(out int pFlags);
        [PreserveSig]
        int EnumSubCommands(out IEnumExplorerCommand ppEnum);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown),
     Guid("a88826f8-186f-4987-aade-ea0cef8fbfe8")]
    public interface IEnumExplorerCommand
    {
        [PreserveSig]
        int Next(uint celt, [MarshalAs(UnmanagedType.Interface)] out IExplorerCommand pUICommand, out uint pceltFetched);
        [PreserveSig]
        int Skip(uint celt);
        [PreserveSig]
        int Reset();
        [PreserveSig]
        int Clone(out IEnumExplorerCommand ppEnum);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown),
     Guid("00000001-0000-0000-C000-000000000046")]
    public interface IClassFactory
    {
        [PreserveSig]
        int CreateInstance(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppvObject);
        [PreserveSig]
        int LockServer(bool fLock);
    }

    // Loads VeqloQuickShell.dll directly and exercises DllGetClassObject,
    // so it verifies the COM surface without needing the sparse package
    // registered (which CI cannot do). Usage:
    //   TestComInterface.exe [path-to-VeqloQuickShell.dll]
    class Program
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int DllGetClassObjectDelegate(
            ref Guid rclsid, ref Guid riid, out IntPtr ppv);

        private static int failures = 0;

        private static void Assert(bool condition, string name)
        {
            if (condition)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("[PASS] " + name);
            }
            else
            {
                failures++;
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[FAIL] " + name);
            }
            Console.ResetColor();
        }

        static int Main(string[] args)
        {
            string dllPath = args.Length > 0 ? args[0] : FindShellDll();
            if (dllPath == null || !File.Exists(dllPath))
            {
                Console.WriteLine("ERROR: VeqloQuickShell.dll not found. " +
                    "Pass its path as the first argument.");
                return 1;
            }
            dllPath = Path.GetFullPath(dllPath);
            Console.WriteLine("Testing COM surface of " + dllPath);

            IntPtr module = LoadLibrary(dllPath);
            if (module == IntPtr.Zero)
            {
                Console.WriteLine("ERROR: LoadLibrary failed with " +
                    Marshal.GetLastWin32Error());
                return 1;
            }

            IntPtr proc = GetProcAddress(module, "DllGetClassObject");
            Assert(proc != IntPtr.Zero, "DllGetClassObject is exported");
            if (proc == IntPtr.Zero) return 1;

            DllGetClassObjectDelegate getClassObject =
                (DllGetClassObjectDelegate)Marshal.GetDelegateForFunctionPointer(
                    proc, typeof(DllGetClassObjectDelegate));

            Guid clsidParent = new Guid("65863AF6-B22D-4C52-BB0F-610D11268E04");
            Guid iidClassFactory = new Guid("00000001-0000-0000-C000-000000000046");
            Guid iidExplorerCommand = new Guid("a08ce4d0-fa25-44ab-b57c-c7b1c323e0b9");

            IntPtr factoryPtr;
            int hr = getClassObject(ref clsidParent, ref iidClassFactory, out factoryPtr);
            Assert(hr == 0 && factoryPtr != IntPtr.Zero,
                "DllGetClassObject(parent CLSID) succeeds");
            if (hr != 0) return 1;

            IClassFactory factory =
                (IClassFactory)Marshal.GetObjectForIUnknown(factoryPtr);
            Marshal.Release(factoryPtr);

            IntPtr commandPtr;
            hr = factory.CreateInstance(IntPtr.Zero, ref iidExplorerCommand,
                out commandPtr);
            Assert(hr == 0 && commandPtr != IntPtr.Zero,
                "Class factory creates the parent command");
            if (hr != 0) return 1;

            IExplorerCommand parent =
                (IExplorerCommand)Marshal.GetObjectForIUnknown(commandPtr);
            Marshal.Release(commandPtr);

            string title;
            hr = parent.GetTitle(IntPtr.Zero, out title);
            Assert(hr == 0 && title == "Veqlo Quick",
                "Parent title is 'Veqlo Quick' (got '" + title + "')");

            int flags;
            hr = parent.GetFlags(out flags);
            const int EcfHasSubcommands = 0x1;
            Assert(hr == 0 && (flags & EcfHasSubcommands) != 0,
                "Parent reports ECF_HASSUBCOMMANDS");

            string icon;
            hr = parent.GetIcon(IntPtr.Zero, out icon);
            Assert(hr == 0 && !string.IsNullOrEmpty(icon) &&
                   icon.IndexOf("VeqloQuick.exe", StringComparison.OrdinalIgnoreCase) >= 0,
                "Parent icon points at VeqloQuick.exe (got '" + icon + "')");

            IEnumExplorerCommand enumerator;
            hr = parent.EnumSubCommands(out enumerator);
            Assert(hr == 0 && enumerator != null, "EnumSubCommands succeeds");
            if (enumerator == null) return 1;

            List<string> titles = new List<string>();
            while (true)
            {
                IExplorerCommand sub;
                uint fetched;
                int nextHr = enumerator.Next(1, out sub, out fetched);
                if (fetched == 0 || sub == null) break;
                string subTitle;
                sub.GetTitle(IntPtr.Zero, out subTitle);
                titles.Add(subTitle);
                Marshal.ReleaseComObject(sub);
                if (nextHr != 0) break;
            }

            Assert(titles.Count == 4,
                "Exactly 4 subcommands (got " + titles.Count + ")");
            Assert(titles.Contains("Convert") && titles.Contains("Compress") &&
                   titles.Contains("Resize") && titles.Contains("Inspect details"),
                "Subcommands are Convert/Compress/Resize/Inspect details (got " +
                string.Join(", ", titles.ToArray()) + ")");

            // Clone must preserve position: after Reset + Skip(2), a clone
            // should continue from the third command.
            enumerator.Reset();
            enumerator.Skip(2);
            IEnumExplorerCommand clone;
            hr = enumerator.Clone(out clone);
            Assert(hr == 0 && clone != null, "Clone succeeds");
            if (clone != null)
            {
                IExplorerCommand third;
                uint fetched;
                clone.Next(1, out third, out fetched);
                string thirdTitle = null;
                if (third != null) third.GetTitle(IntPtr.Zero, out thirdTitle);
                Assert(thirdTitle == "Resize",
                    "Clone preserves position (expected Resize, got '" +
                    thirdTitle + "')");
                if (third != null) Marshal.ReleaseComObject(third);
                Marshal.ReleaseComObject(clone);
            }

            Marshal.ReleaseComObject(enumerator);
            Marshal.ReleaseComObject(parent);
            Marshal.ReleaseComObject(factory);

            Console.WriteLine(failures == 0
                ? "All COM tests passed."
                : failures + " COM test(s) failed.");
            return failures == 0 ? 0 : 1;
        }

        private static string FindShellDll()
        {
            string[] candidates = new string[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "VeqloQuickShell.dll"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    @"..\package\VeqloQuickShell.dll"),
                Path.Combine(Environment.CurrentDirectory,
                    @"package\VeqloQuickShell.dll")
            };
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }
    }
}
