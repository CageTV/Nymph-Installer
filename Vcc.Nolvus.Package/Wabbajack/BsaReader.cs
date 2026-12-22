using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Vcc.Nolvus.Package.Wabbajack
{
    /* Reads single files out of a Skyrim BSA (v103/v104 zlib, v105 LZ4 frames). */
    public class BsaReader : IDisposable
    {
        private struct Entry
        {
            public long Offset;
            public int Size;
            public bool Compressed;
        }

        private readonly FileStream Stream;
        private readonly BinaryReader Reader;
        private readonly uint Version;
        private readonly uint ArchiveFlags;
        private readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private static readonly Encoding Latin = Encoding.GetEncoding(1252);

        public BsaReader(FileStream Input)
        {
            Stream = Input;
            Reader = new BinaryReader(Stream);

            var Magic = Reader.ReadBytes(4);
            if (Magic[0] != 'B' || Magic[1] != 'S' || Magic[2] != 'A') throw new InvalidDataException("Not a BSA archive");

            Version = Reader.ReadUInt32();
            Reader.ReadUInt32(); // header size
            ArchiveFlags = Reader.ReadUInt32();
            var FolderCount = Reader.ReadUInt32();
            var FileCount = Reader.ReadUInt32();
            Reader.ReadUInt32(); // total folder name length
            var FileNamesLength = Reader.ReadUInt32();
            Reader.ReadUInt32(); // file flags

            var Counts = new uint[FolderCount];

            for (var i = 0; i < FolderCount; i++)
            {
                Reader.ReadUInt64();
                Counts[i] = Reader.ReadUInt32();

                if (Version == 105)
                {
                    Reader.ReadUInt32();
                    Reader.ReadUInt64();
                }
                else
                {
                    Reader.ReadUInt32();
                }
            }

            var Folders = new List<string>();
            var Records = new List<Entry>();
            var DefaultCompressed = (ArchiveFlags & 0x4) != 0;

            for (var i = 0; i < FolderCount; i++)
            {
                var Folder = string.Empty;

                if ((ArchiveFlags & 0x1) != 0)
                {
                    var Length = Reader.ReadByte();
                    var Bytes = Reader.ReadBytes(Length);
                    Folder = Latin.GetString(Bytes, 0, Math.Max(0, Length - 1));
                }

                for (var k = 0; k < Counts[i]; k++)
                {
                    Reader.ReadUInt64();
                    var Size = Reader.ReadUInt32();
                    var Offset = Reader.ReadUInt32();

                    Folders.Add(Folder);
                    Records.Add(new Entry
                    {
                        Offset = Offset,
                        Size = (int)(Size & 0x3FFFFFFF),
                        Compressed = DefaultCompressed ^ ((Size & 0x40000000) != 0)
                    });
                }
            }

            if ((ArchiveFlags & 0x2) != 0)
            {
                var Names = Latin.GetString(Reader.ReadBytes((int)FileNamesLength)).Split('\0');

                for (var i = 0; i < Records.Count && i < Names.Length; i++)
                {
                    var Path = Folders[i].Length > 0 ? Folders[i] + "\\" + Names[i] : Names[i];
                    Entries[Path.Replace('/', '\\')] = Records[i];
                }
            }
        }

        public static BsaReader Open(string FilePath)
        {
            var Handle = ZetaLongPaths.ZlpIOHelper.CreateFileHandle(FilePath, ZetaLongPaths.Native.CreationDisposition.OpenExisting, ZetaLongPaths.Native.FileAccess.GenericRead, ZetaLongPaths.Native.FileShare.Read);
            return new BsaReader(new FileStream(Handle, FileAccess.Read, 1 << 16));
        }

        public bool Contains(string InnerPath)
        {
            return Entries.ContainsKey(InnerPath.Replace('/', '\\').TrimStart('\\'));
        }

        public byte[] Read(string InnerPath)
        {
            Entry E;

            if (!Entries.TryGetValue(InnerPath.Replace('/', '\\').TrimStart('\\'), out E))
            {
                return null;
            }

            lock (Stream)
            {
                Stream.Seek(E.Offset, SeekOrigin.Begin);
                var Size = E.Size;

                if ((ArchiveFlags & 0x100) != 0 && Version >= 104)
                {
                    var NameLength = Reader.ReadByte();
                    Reader.ReadBytes(NameLength);
                    Size -= NameLength + 1;
                }

                if (!E.Compressed)
                {
                    return Reader.ReadBytes(Size);
                }

                var Original = (int)Reader.ReadUInt32();
                var Data = Reader.ReadBytes(Size - 4);

                if (Version == 105)
                {
                    return Lz4.DecodeFrame(Data, Original);
                }

                using (var Input = new MemoryStream(Data, 2, Data.Length - 2))
                using (var Inflate = new DeflateStream(Input, CompressionMode.Decompress))
                using (var Output = new MemoryStream(Original))
                {
                    Inflate.CopyTo(Output);
                    return Output.ToArray();
                }
            }
        }

        public void Dispose()
        {
            Reader.Dispose();
        }
    }

    /* LZ4 frame decoder (blocks may depend on earlier blocks, so everything decodes into one buffer). */
    public static class Lz4
    {
        public static byte[] DecodeFrame(byte[] Src, int ExpectedSize)
        {
            int I = 0;

            if (BitConverter.ToUInt32(Src, 0) != 0x184D2204) throw new InvalidDataException("Not an LZ4 frame");
            I = 4;
            var Flags = Src[I++];
            I++; // block descriptor
            if ((Flags & 0x08) != 0) I += 8;
            if ((Flags & 0x01) != 0) I += 4;
            I++; // header checksum

            var Out = new byte[Math.Max(ExpectedSize, 0)];
            var O = 0;

            while (I + 4 <= Src.Length)
            {
                var BlockSize = BitConverter.ToUInt32(Src, I);
                I += 4;
                if (BlockSize == 0) break;

                var Length = (int)(BlockSize & 0x7FFFFFFF);

                if ((BlockSize & 0x80000000) != 0)
                {
                    Ensure(ref Out, O + Length);
                    Buffer.BlockCopy(Src, I, Out, O, Length);
                    O += Length;
                }
                else
                {
                    O = DecodeBlock(Src, I, Length, ref Out, O);
                }

                I += Length;
                if ((Flags & 0x10) != 0) I += 4;
            }

            if (O != Out.Length)
            {
                Array.Resize(ref Out, O);
            }

            return Out;
        }

        private static void Ensure(ref byte[] Out, int Size)
        {
            if (Size > Out.Length)
            {
                Array.Resize(ref Out, Math.Max(Size, Out.Length * 2));
            }
        }

        private static int DecodeBlock(byte[] Src, int Start, int Length, ref byte[] Out, int O)
        {
            var I = Start;
            var End = Start + Length;

            while (I < End)
            {
                var Token = Src[I++];
                var Literal = Token >> 4;

                if (Literal == 15)
                {
                    byte B;
                    do { B = Src[I++]; Literal += B; } while (B == 255);
                }

                Ensure(ref Out, O + Literal);
                Buffer.BlockCopy(Src, I, Out, O, Literal);
                I += Literal;
                O += Literal;

                if (I >= End) break;

                var Offset = Src[I] | (Src[I + 1] << 8);
                I += 2;
                var Match = Token & 15;

                if (Match == 15)
                {
                    byte B;
                    do { B = Src[I++]; Match += B; } while (B == 255);
                }

                Match += 4;
                Ensure(ref Out, O + Match);
                var From = O - Offset;

                for (var k = 0; k < Match; k++)
                {
                    Out[O + k] = Out[From + k];
                }

                O += Match;
            }

            return O;
        }
    }
}
