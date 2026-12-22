using System;
using System.IO;

namespace Vcc.Nolvus.Package.Wabbajack
{
    /* xxHash64 (seed 0), the file hash Wabbajack uses. Wabbajack writes it as Base64 of the little-endian 8 bytes. */
    public static class XXHash64
    {
        private const ulong P1 = 11400714785074694791UL;
        private const ulong P2 = 14029467366897019727UL;
        private const ulong P3 = 1609587929392839161UL;
        private const ulong P4 = 9650029242287828579UL;
        private const ulong P5 = 2870177450012600261UL;

        private static ulong Rotl(ulong X, int R) { return (X << R) | (X >> (64 - R)); }
        private static ulong Round(ulong Acc, ulong Input) { Acc += Input * P2; Acc = Rotl(Acc, 31); return Acc * P1; }
        private static ulong Merge(ulong Acc, ulong Val) { Acc ^= Round(0, Val); return Acc * P1 + P4; }

        public static string ToBase64(ulong Hash)
        {
            return Convert.ToBase64String(BitConverter.GetBytes(Hash));
        }

        public static string HashFile(string FilePath, Action<int> Progress = null)
        {
            using (var Stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            {
                return ToBase64(Compute(Stream, Progress));
            }
        }

        public static string HashBytes(byte[] Data)
        {
            using (var Stream = new MemoryStream(Data))
            {
                return ToBase64(Compute(Stream, null));
            }
        }

        public static ulong Compute(Stream Input, Action<int> Progress)
        {
            var Buffer = new byte[1 << 20];
            ulong V1 = unchecked(P1 + P2), V2 = P2, V3 = 0, V4 = unchecked(0UL - P1);
            long Total = 0;
            long Length = Input.CanSeek ? Input.Length : 0;
            int LastPct = -1;
            // carry holds up to 31 bytes left over between reads
            var Carry = new byte[32];
            int CarryLen = 0;
            bool Big = false;

            int Read;
            while ((Read = Input.Read(Buffer, 0, Buffer.Length)) > 0)
            {
                int Pos = 0;
                Total += Read;

                if (CarryLen > 0)
                {
                    int Need = Math.Min(32 - CarryLen, Read);
                    Array.Copy(Buffer, 0, Carry, CarryLen, Need);
                    CarryLen += Need;
                    Pos = Need;

                    if (CarryLen == 32)
                    {
                        Big = true;
                        V1 = Round(V1, BitConverter.ToUInt64(Carry, 0));
                        V2 = Round(V2, BitConverter.ToUInt64(Carry, 8));
                        V3 = Round(V3, BitConverter.ToUInt64(Carry, 16));
                        V4 = Round(V4, BitConverter.ToUInt64(Carry, 24));
                        CarryLen = 0;
                    }
                }

                while (Pos + 32 <= Read)
                {
                    Big = true;
                    V1 = Round(V1, BitConverter.ToUInt64(Buffer, Pos));
                    V2 = Round(V2, BitConverter.ToUInt64(Buffer, Pos + 8));
                    V3 = Round(V3, BitConverter.ToUInt64(Buffer, Pos + 16));
                    V4 = Round(V4, BitConverter.ToUInt64(Buffer, Pos + 24));
                    Pos += 32;
                }

                if (Pos < Read)
                {
                    Array.Copy(Buffer, Pos, Carry, CarryLen, Read - Pos);
                    CarryLen += Read - Pos;
                }

                if (Progress != null && Length > 0)
                {
                    int Pct = (int)(Total * 100 / Length);
                    if (Pct != LastPct) { LastPct = Pct; Progress(Pct); }
                }
            }

            ulong H;

            if (Big)
            {
                H = Rotl(V1, 1) + Rotl(V2, 7) + Rotl(V3, 12) + Rotl(V4, 18);
                H = Merge(H, V1); H = Merge(H, V2); H = Merge(H, V3); H = Merge(H, V4);
            }
            else
            {
                H = P5;
            }

            H += (ulong)Total;

            int I = 0;
            while (I + 8 <= CarryLen)
            {
                H ^= Round(0, BitConverter.ToUInt64(Carry, I));
                H = Rotl(H, 27) * P1 + P4;
                I += 8;
            }
            if (I + 4 <= CarryLen)
            {
                H ^= BitConverter.ToUInt32(Carry, I) * P1;
                H = Rotl(H, 23) * P2 + P3;
                I += 4;
            }
            while (I < CarryLen)
            {
                H ^= Carry[I] * P5;
                H = Rotl(H, 11) * P1;
                I++;
            }

            H ^= H >> 33; H *= P2; H ^= H >> 29; H *= P3; H ^= H >> 32;
            return H;
        }
    }
}
