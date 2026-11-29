using System.Runtime.InteropServices;
using System.Text;

namespace XtremePlayer.Services
{
    /// <summary>
    /// Protects sensitive strings using the Windows Data Protection API (DPAPI) scoped to the current user.
    /// </summary>
    internal static class DpapiHelper
    {
        private const string Prefix = "dpapi:";
        private const int CryptProtectUiForbidden = 0x1;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DataBlob
        {
            public int cbData;
            public IntPtr pbData;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(
            ref DataBlob pDataIn,
            string? szDataDescr,
            IntPtr pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            out DataBlob pDataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(
            ref DataBlob pDataIn,
            IntPtr ppszDataDescr,
            IntPtr pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            out DataBlob pDataOut);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LocalFree(IntPtr hMem);

        public static string Protect(string? plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return string.Empty;
            if (plainText.StartsWith(Prefix, StringComparison.Ordinal)) return plainText;

            var inputBytes = Encoding.UTF8.GetBytes(plainText);
            var inBlob = new DataBlob();
            var outBlob = new DataBlob();

            try
            {
                inBlob.cbData = inputBytes.Length;
                inBlob.pbData = Marshal.AllocHGlobal(inputBytes.Length);
                Marshal.Copy(inputBytes, 0, inBlob.pbData, inputBytes.Length);

                if (!CryptProtectData(ref inBlob, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob))
                    return plainText;

                var outputBytes = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, outputBytes, 0, outBlob.cbData);
                return Prefix + Convert.ToBase64String(outputBytes);
            }
            finally
            {
                if (inBlob.pbData != IntPtr.Zero)
                    Marshal.FreeHGlobal(inBlob.pbData);
                if (outBlob.pbData != IntPtr.Zero)
                    LocalFree(outBlob.pbData);
            }
        }

        public static string Unprotect(string? storedText)
        {
            if (string.IsNullOrEmpty(storedText)) return string.Empty;
            if (!storedText.StartsWith(Prefix, StringComparison.Ordinal)) return storedText;

            var base64 = storedText.Substring(Prefix.Length);
            byte[] inputBytes;
            try
            {
                inputBytes = Convert.FromBase64String(base64);
            }
            catch
            {
                return string.Empty;
            }

            var inBlob = new DataBlob();
            var outBlob = new DataBlob();

            try
            {
                inBlob.cbData = inputBytes.Length;
                inBlob.pbData = Marshal.AllocHGlobal(inputBytes.Length);
                Marshal.Copy(inputBytes, 0, inBlob.pbData, inputBytes.Length);

                if (!CryptUnprotectData(ref inBlob, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob))
                    return string.Empty;

                var outputBytes = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, outputBytes, 0, outBlob.cbData);
                return Encoding.UTF8.GetString(outputBytes);
            }
            finally
            {
                if (inBlob.pbData != IntPtr.Zero)
                    Marshal.FreeHGlobal(inBlob.pbData);
                if (outBlob.pbData != IntPtr.Zero)
                    LocalFree(outBlob.pbData);
            }
        }
    }
}
