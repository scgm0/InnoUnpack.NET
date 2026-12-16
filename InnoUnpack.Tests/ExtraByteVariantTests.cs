using InnoUnpack.NET;
using InnoUnpack.NET.Metadata;
using InnoUnpack.NET.Reading;

namespace InnoUnpack.Tests;

// Synthetic setup data: an all-zero header block has no strings or entries, so only its length
// tells the stock layout from the variant with one extra byte.
public class ExtraByteVariantTests {
	[Theory]
	[InlineData("Inno Setup Setup Data (5.3.9)")]
	[InlineData("Inno Setup Setup Data (5.3.10)")]
	[InlineData("Inno Setup Setup Data (5.3.10) (u)")]
	[InlineData("Inno Setup Setup Data (5.4.2)")]
	[InlineData("Inno Setup Setup Data (5.4.2) (u)")]
	[InlineData("Inno Setup Setup Data (5.5.0)")]
	[InlineData("Inno Setup Setup Data (5.5.0) (u)")]
	public void HeaderOneByteLongerSelectsVariant(string signature) {
		var stock = Enumerable.Range(0, 1024).First(n => TryLoad(signature, n) is { Revision: 0 });
		var stockVersion = TryLoad(signature, stock)!.Value;

		var variant = TryLoad(signature, stock + 1);
		Assert.NotNull(variant);
		Assert.Equal(1u, variant.Value.Revision);
		Assert.Equal((stockVersion.Major, stockVersion.Minor, stockVersion.Patch), (variant.Value.Major, variant.Value.Minor, variant.Value.Patch));
	}

	[Fact]
	public void Unicode539HasNoVariant() {
		const string signature = "Inno Setup Setup Data (5.3.9) (u)";
		var stock = Enumerable.Range(0, 1024).First(n => TryLoad(signature, n) is not null);
		Assert.Null(TryLoad(signature, stock + 1));
	}

	static private InnoVersion? TryLoad(string signature, int headerLength) {
		MemoryStream stream = new();
		var buffer = new byte[64];
		System.Text.Encoding.ASCII.GetBytes(signature).CopyTo(buffer, 0);
		stream.Write(buffer);
		WriteStoredBlock(stream, new byte[headerLength]);
		WriteStoredBlock(stream, []);
		stream.Position = 0;
		try {
			return InnoSetupInfo.Load(stream, 0).Version;
		} catch (Exception ex) when (ex is InnoFormatException or InnoUnsupportedException) {
			return null;
		}
	}

	static private void WriteStoredBlock(Stream stream, byte[] payload) {
		MemoryStream body = new();
		foreach (var chunk in payload.Chunk(4096)) {
			body.Write(BitConverter.GetBytes(Crc32.Compute(chunk)));
			body.Write(chunk);
		}

		byte[] header = [.. BitConverter.GetBytes((uint)body.Length), 0];
		stream.Write(BitConverter.GetBytes(Crc32.Compute(header)));
		stream.Write(header);
		stream.Write(body.ToArray());
	}
}
