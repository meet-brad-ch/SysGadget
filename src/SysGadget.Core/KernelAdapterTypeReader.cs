using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace SysGadget.Core
{
    /// <summary>Asks the Windows graphics kernel (D3DKMT functions of gdi32.dll) for the type of an adapter.</summary>
    public static class KernelAdapterTypeReader
    {
        private const int AdapterTypeQuery = 15; // KMTQAITYPE_ADAPTERTYPE

        [StructLayout(LayoutKind.Sequential)]
        private struct OpenAdapterFromLuid
        {
            public uint LuidLow;
            public int LuidHigh;
            public uint Adapter;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct QueryAdapterInfo
        {
            public uint Adapter;
            public int Type;
            public IntPtr Data;
            public uint DataSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CloseAdapter
        {
            public uint Adapter;
        }

        [DllImport("gdi32.dll")]
        private static extern int D3DKMTOpenAdapterFromLuid(ref OpenAdapterFromLuid request);

        [DllImport("gdi32.dll")]
        private static extern int D3DKMTQueryAdapterInfo(ref QueryAdapterInfo request);

        [DllImport("gdi32.dll")]
        private static extern int D3DKMTCloseAdapter(ref CloseAdapter request);

        /// <summary>Reads the type of one adapter.</summary>
        /// <param name="luidHigh">High part of the adapter LUID.</param>
        /// <param name="luidLow">Low part of the adapter LUID.</param>
        /// <returns>The adapter type.</returns>
        /// <exception cref="InvalidOperationException">A kernel call failed; the message names the call and its status.</exception>
        public static GpuAdapterType Read(int luidHigh, uint luidLow)
        {
            OpenAdapterFromLuid open = new OpenAdapterFromLuid { LuidLow = luidLow, LuidHigh = luidHigh };
            Check(D3DKMTOpenAdapterFromLuid(ref open), nameof(D3DKMTOpenAdapterFromLuid));
            try
            {
                return new GpuAdapterType(ReadFlags(open.Adapter));
            }
            finally
            {
                CloseAdapter close = new CloseAdapter { Adapter = open.Adapter };
                Check(D3DKMTCloseAdapter(ref close), nameof(D3DKMTCloseAdapter));
            }
        }

        private static uint ReadFlags(uint adapter)
        {
            IntPtr data = Marshal.AllocHGlobal(sizeof(uint));
            try
            {
                QueryAdapterInfo query = new QueryAdapterInfo
                {
                    Adapter = adapter,
                    Type = AdapterTypeQuery,
                    Data = data,
                    DataSize = sizeof(uint),
                };
                Check(D3DKMTQueryAdapterInfo(ref query), nameof(D3DKMTQueryAdapterInfo));
                return unchecked((uint)Marshal.ReadInt32(data));
            }
            finally
            {
                Marshal.FreeHGlobal(data);
            }
        }

        private static void Check(int status, string call)
        {
            if (status < 0)
            {
                throw new InvalidOperationException(call + " failed, NTSTATUS 0x" + status.ToString("x8", CultureInfo.InvariantCulture));
            }
        }
    }
}
