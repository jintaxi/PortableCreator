using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;

namespace PortableCreator.IconEdit
{
    public static class IconUtil
    {
        private static readonly GetIconDataDelegate _getIconData;

        static IconUtil()
        {
            var dynamicMethod = new DynamicMethod("GetIconData", typeof(byte[]), [typeof(Icon)], typeof(Icon));
            FieldInfo field = typeof(Icon).GetField("iconData", BindingFlags.Instance | BindingFlags.NonPublic)!;
            ILGenerator ilGenerator = dynamicMethod.GetILGenerator();
            ilGenerator.Emit(OpCodes.Ldarg_0);
            ilGenerator.Emit(OpCodes.Ldfld, field);
            ilGenerator.Emit(OpCodes.Ret);
            _getIconData = (GetIconDataDelegate)dynamicMethod.CreateDelegate(typeof(GetIconDataDelegate));
        }

        public static Icon[] Split(this Icon icon)
        {
            if (icon == null)
                throw new ArgumentNullException(nameof(icon));

            byte[] iconData = GetIconData(icon);
            var list = new List<Icon>();
            int num = BitConverter.ToUInt16(iconData, 4);

            for (int i = 0; i < num; i++)
            {
                int num2 = BitConverter.ToInt32(iconData, 6 + 16 * i + 8);
                int num3 = BitConverter.ToInt32(iconData, 6 + 16 * i + 12);

                using var binaryWriter = new BinaryWriter(new MemoryStream(22 + num2));
                binaryWriter.Write(iconData, 0, 4);
                binaryWriter.Write((short)1);
                binaryWriter.Write(iconData, 6 + 16 * i, 12);
                binaryWriter.Write(22);
                binaryWriter.Write(iconData, num3, num2);
                binaryWriter.BaseStream.Seek(0L, SeekOrigin.Begin);
                list.Add(new Icon(binaryWriter.BaseStream));
            }

            return [.. list];
        }

        public static Icon? TryGetIcon(this Icon icon, Size size, int bits, bool tryResize, bool tryRedefineBitsCount)
            => icon.Split().TryGetIcon(size, bits, tryResize, tryRedefineBitsCount);

        public static Icon? TryGetIcon(this Icon[] icons, Size size, int bits, bool tryResize, bool tryRedefineBitsCount)
        {
            foreach (Icon icon in icons)
            {
                if (icon.Size == size && icon.GetBitCount() == bits)
                    return icon;
            }

            if (!tryResize && !tryRedefineBitsCount)
                return null;

            Icon? icon2 = null;
            foreach (Icon icon3 in icons)
            {
                bool flag = (icon3.Size == size || tryResize) &&
                    ((icon3.Size.Height > size.Height && (icon2 == null || icon3.Size.Height > icon2.Size.Height)) ||
                     (icon3.Size.Height < size.Height && (icon2 == null || icon3.Size.Height > icon2.Size.Height)));

                if (!flag)
                {
                    int bitCount = icon3.GetBitCount();
                    int bitCount2 = icon2?.GetBitCount() ?? 0;
                    flag = (bitCount == bits || tryRedefineBitsCount) &&
                        ((bitCount > bits && (icon2 == null || bitCount > bitCount2)) ||
                         (bitCount < bits && (icon2 == null || bitCount > bitCount2)));
                }

                if (flag)
                    icon2 = icon3;
            }

            return icon2;
        }

        public static Bitmap ToBitmap(Icon icon)
        {
            if (icon == null)
                throw new ArgumentNullException(nameof(icon));

            using var memoryStream = new MemoryStream();
            icon.Save(memoryStream);
            using var bitmap = (Bitmap)Image.FromStream(memoryStream);
            return new Bitmap(bitmap);
        }

        public static int GetBitCount(this Icon icon)
        {
            if (icon == null)
                throw new ArgumentNullException(nameof(icon));

            byte[] iconData = GetIconData(icon);

            if (iconData.Length >= 51 && iconData[22] == 137 && iconData[23] == 80 && iconData[24] == 78 &&
                iconData[25] == 71 && iconData[26] == 13 && iconData[27] == 10 && iconData[28] == 26 &&
                iconData[29] == 10 && iconData[30] == 0 && iconData[31] == 0 && iconData[32] == 0 &&
                iconData[33] == 13 && iconData[34] == 73 && iconData[35] == 72 && iconData[36] == 68 &&
                iconData[37] == 82)
            {
                return iconData[47] switch
                {
                    0 => iconData[46],
                    2 => iconData[46] * 3,
                    3 => iconData[46],
                    4 => iconData[46] * 2,
                    6 => iconData[46] * 4,
                    _ => throw new ArgumentException("The icon is corrupt. Couldn't read the header.", nameof(icon))
                };
            }
            else if (iconData.Length >= 22)
            {
                return BitConverter.ToUInt16(iconData, 12);
            }

            throw new ArgumentException("The icon is corrupt. Couldn't read the header.", nameof(icon));
        }

        private static byte[] GetIconData(Icon icon)
        {
            byte[]? array = _getIconData(icon);
            if (array != null)
                return array;

            using var memoryStream = new MemoryStream();
            icon.Save(memoryStream);
            return memoryStream.ToArray();
        }

        private delegate byte[]? GetIconDataDelegate(Icon icon);
    }
}
