using System;
using System.IO;
using System.Text;

namespace Vcc.Nolvus.Package.Wabbajack
{
    /* Applies an Octodiff delta (the patch format Wabbajack stores in the .wabbajack for PatchedFromArchive files). */
    public static class OctoDiff
    {
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("OCTODELTA");
        private static readonly byte[] EndOfMeta = Encoding.ASCII.GetBytes(">>>");

        public static void Apply(Stream Basis, byte[] Delta, Stream Output)
        {
            using (var Reader = new BinaryReader(new MemoryStream(Delta)))
            {
                var Header = Reader.ReadBytes(Magic.Length);
                for (int i = 0; i < Magic.Length; i++)
                {
                    if (Header.Length != Magic.Length || Header[i] != Magic[i]) throw new InvalidDataException("Not an Octodiff delta");
                }

                Reader.ReadByte();              // version
                Reader.ReadString();            // hash algorithm
                var HashLength = Reader.ReadInt32();
                Reader.ReadBytes(HashLength);   // expected hash of the new file
                var End = Reader.ReadBytes(3);
                if (End.Length != 3 || End[0] != EndOfMeta[0] || End[1] != EndOfMeta[1] || End[2] != EndOfMeta[2])
                {
                    throw new InvalidDataException("Bad Octodiff header");
                }

                var Buffer = new byte[1 << 20];

                while (Reader.BaseStream.Position < Reader.BaseStream.Length)
                {
                    var Command = Reader.ReadByte();

                    if (Command == 0x60)
                    {
                        var Offset = Reader.ReadInt64();
                        var Length = Reader.ReadInt64();
                        Basis.Seek(Offset, SeekOrigin.Begin);

                        while (Length > 0)
                        {
                            var N = Basis.Read(Buffer, 0, (int)Math.Min(Buffer.Length, Length));
                            if (N <= 0) throw new EndOfStreamException("Octodiff copy past the end of the source file");
                            Output.Write(Buffer, 0, N);
                            Length -= N;
                        }
                    }
                    else if (Command == 0x80)
                    {
                        var Length = Reader.ReadInt64();

                        while (Length > 0)
                        {
                            var N = Reader.Read(Buffer, 0, (int)Math.Min(Buffer.Length, Length));
                            if (N <= 0) throw new EndOfStreamException("Octodiff data past the end of the delta");
                            Output.Write(Buffer, 0, N);
                            Length -= N;
                        }
                    }
                    else
                    {
                        throw new InvalidDataException("Unknown Octodiff command " + Command);
                    }
                }
            }
        }
    }
}
