using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PortableCreator.IconEdit
{
    public class IconExtractor
    {
        public string FileName { get; private set; }

        public int Count => _iconData.Length;

        public IconExtractor(string fileName)
        {
            Initialize(fileName);
        }

        public Icon GetIcon(int index)
        {
            if (index < 0 || Count <= index)
                throw new ArgumentOutOfRangeException(nameof(index));

            using var memoryStream = new MemoryStream(_iconData[index]);
            return new Icon(memoryStream);
        }

        public Icon[] GetAllIcons()
        {
            var list = new List<Icon>();
            for (int i = 0; i < Count; i++)
                list.Add(GetIcon(i));
            return [.. list];
        }

        public void Save(int index, Stream outputStream)
        {
            if (index < 0 || Count <= index)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (outputStream == null)
                throw new ArgumentNullException(nameof(outputStream));

            byte[] array = _iconData[index];
            outputStream.Write(array, 0, array.Length);
        }

        private void Initialize(string fileName)
        {
            if (fileName == null)
                throw new ArgumentNullException(nameof(fileName));

            IntPtr hModule = IntPtr.Zero;
            try
            {
                hModule = NativeMethods.LoadLibraryEx(fileName, IntPtr.Zero, 2U);
                if (hModule == IntPtr.Zero)
                    throw new Win32Exception();

                FileName = GetFileName(hModule);
                var tmpData = new List<byte[]>();

                EnumResNameProc enumResNameProc = delegate (IntPtr h, IntPtr t, IntPtr name, IntPtr l)
                {
                    byte[] dataFromResource = GetDataFromResource(hModule, RtGroupIcon, name);
                    int num = BitConverter.ToUInt16(dataFromResource, 4);
                    int num2 = 6 + 16 * num;

                    for (int i = 0; i < num; i++)
                        num2 += BitConverter.ToInt32(dataFromResource, 6 + 14 * i + 8);

                    using var binaryWriter = new BinaryWriter(new MemoryStream(num2));
                    binaryWriter.Write(dataFromResource, 0, 6);

                    int num3 = 6 + 16 * num;
                    for (int j = 0; j < num; j++)
                    {
                        ushort num4 = BitConverter.ToUInt16(dataFromResource, 6 + 14 * j + 12);
                        byte[] dataFromResource2 = GetDataFromResource(hModule, RtIcon, (IntPtr)((int)num4));
                        binaryWriter.Seek(6 + 16 * j, SeekOrigin.Begin);
                        binaryWriter.Write(dataFromResource, 6 + 14 * j, 8);
                        binaryWriter.Write(dataFromResource2.Length);
                        binaryWriter.Write(num3);
                        binaryWriter.Seek(num3, SeekOrigin.Begin);
                        binaryWriter.Write(dataFromResource2, 0, dataFromResource2.Length);
                        num3 += dataFromResource2.Length;
                    }

                    tmpData.Add(((MemoryStream)binaryWriter.BaseStream).ToArray());
                    return true;
                };

                NativeMethods.EnumResourceNames(hModule, RtGroupIcon, enumResNameProc, IntPtr.Zero);
                _iconData = [.. tmpData];
            }
            finally
            {
                if (hModule != IntPtr.Zero)
                    NativeMethods.FreeLibrary(hModule);
            }
        }

        private byte[] GetDataFromResource(IntPtr hModule, IntPtr type, IntPtr name)
        {
            IntPtr intPtr = NativeMethods.FindResource(hModule, name, type);
            if (intPtr == IntPtr.Zero)
                throw new Win32Exception();

            IntPtr intPtr2 = NativeMethods.LoadResource(hModule, intPtr);
            if (intPtr2 == IntPtr.Zero)
                throw new Win32Exception();

            IntPtr intPtr3 = NativeMethods.LockResource(intPtr2);
            if (intPtr3 == IntPtr.Zero)
                throw new Win32Exception();

            uint num = NativeMethods.SizeofResource(hModule, intPtr);
            if (num == 0U)
                throw new Win32Exception();

            byte[] array = new byte[num];
            Marshal.Copy(intPtr3, array, 0, array.Length);
            return array;
        }

        private string GetFileName(IntPtr hModule)
        {
            StringBuilder stringBuilder = new StringBuilder(260);
            if (NativeMethods.GetMappedFileName(NativeMethods.GetCurrentProcess(), hModule, stringBuilder, stringBuilder.Capacity) == 0)
                throw new Win32Exception();

            string text = stringBuilder.ToString();
            for (char c = 'A'; c <= 'Z'; c += '\u0001')
            {
                string text2 = c.ToString() + ":";
                StringBuilder stringBuilder2 = new StringBuilder(260);
                if (NativeMethods.QueryDosDevice(text2, stringBuilder2, stringBuilder2.Capacity) != 0)
                {
                    string text3 = stringBuilder2.ToString();
                    if (text.StartsWith(text3))
                        return text2 + text.Substring(text3.Length);
                }
            }
            return text;
        }

        private const uint LoadLibraryAsDatafile = 2U;
        private static readonly IntPtr RtIcon = (IntPtr)3;
        private static readonly IntPtr RtGroupIcon = (IntPtr)14;
        private const int MaxPath = 260;
        private byte[][] _iconData;
    }
}
