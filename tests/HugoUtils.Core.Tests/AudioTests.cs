using System.Diagnostics;
using System.Text;
using HugoUtils.Core.Audio;
using HugoUtils.Core.IO;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class AudioTests
{
    [TestMethod]
    [DataRow("https://www.youtube.com/watch?v=aqz-KE-bpKQ", true)]
    [DataRow("youtu.be/aqz-KE-bpKQ", true)]
    [DataRow(" https://music.youtube.com/playlist?list=PL123 ", true)]
    [DataRow("https://youtube.com.evil.com/watch?v=1", false)]
    [DataRow("https://www.youtube.com/", false)]
    [DataRow("file:///C:/Windows/win.ini", false)]
    [DataRow("--exec calc", false)]
    [DataRow("", false)]
    [DataRow(null, false)]
    public void Link_AcceptsOnlyYouTube(string? text, bool expected)
    {
        Assert.AreEqual(expected, YouTubeLink.TryParse(text, out _));
    }

    [TestMethod]
    public void AddTrack_IgnoresDuplicatesAndOtherLines()
    {
        List<AudioTrack> tracks = [];
        foreach (string line in new[] { "id1\tFirst\tsong", "[info] Text", "id1\tFirst\tsong", "id2\tCanción ñ 日本" })
        {
            YouTubeAudioDownloader.AddTrack(tracks, line);
        }

        CollectionAssert.AreEqual(
            new[] { new AudioTrack("id1", "First\tsong"), new AudioTrack("id2", "Canción ñ 日本") }, tracks);
    }

    [TestMethod]
    [DataRow("50/200", 25)]
    [DataRow("200/200", 100)]
    [DataRow("10/NA", 0)]
    [DataRow("[download] text", 0)]
    public void ParseProgress_ReadsTheTemplate(string line, double expected)
    {
        Assert.AreEqual(expected, YouTubeAudioDownloader.ParseProgress(line));
    }

    [TestMethod]
    [DataRow("AC/DC: \"Live\"?", "AC_DC_ _Live__")]
    [DataRow(" ... ", "id")]
    [DataRow("Song.", "Song")]
    public void SafeName_RemovesInvalidCharacters(string title, string expected)
    {
        Assert.AreEqual(expected, OutputFile.GetSafeName(title, "id"));
    }

    [TestMethod]
    [DataRow("ERROR: Unable to download API page: ([Errno 11001] getaddrinfo failed)", true)]
    [DataRow("ERROR: Unable to connect to proxy: [WinError 10061] No connection could be made", true)]
    [DataRow("ERROR: [youtube] id: Video unavailable", false)]
    public void ConnectionErrors_AreNotVideoErrors(string error, bool expected)
    {
        Assert.AreEqual(expected, YtDlp.IsConnectionError(error));
    }

    [TestMethod]
    [DataRow("WARNING: text\nERROR: [youtube] id: Video unavailable", "[youtube] id: Video unavailable")]
    [DataRow("ERROR: No formats; please report this issue on https://example.com", "No formats")]
    [DataRow("Unknown", "Unknown")]
    public void Reason_KeepsOnlyTheUsefulText(string error, string expected)
    {
        Assert.AreEqual(expected, YtDlp.GetReason(error));
    }

    [TestMethod]
    [DataRow("yt-dlp.exe", "2026.12.12")]
    [DataRow("qjs.exe", "0.19.0")]
    public async Task IncludedTools_HaveTheDocumentedVersion(string tool, string version)
    {
        ProcessStartInfo start = new(Path.Combine(AppContext.BaseDirectory, "Tools", tool), ["--version"])
        {
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        };
        using Process process = Process.Start(start)!;
        Assert.Contains(version, await process.StandardOutput.ReadToEndAsync());
    }

    // The GitHub servers do not have the audio codecs of Windows.
    [TestMethod]
    [CICondition(ConditionMode.Exclude)]
    public async Task Encoder_WritesStereoMp3At320Kbps()
    {
        using TemporaryFolder folder = new();
        string source = CreateTone(folder.File("tone.wav"));
        string target = folder.File("tone.mp3");
        await using (FileStream output = File.Create(target))
        {
            await Mp3Encoder.EncodeAsync(source, output, null, CancellationToken.None);
        }

        byte[] mp3 = await File.ReadAllBytesAsync(target);
        int start = mp3.AsSpan().IndexOf<byte>([0xFF, 0xFB]);

        // MPEG-1 Layer III header: 0xE means 320 kbps and 0 means 44.1 kHz.
        Assert.IsGreaterThanOrEqualTo(0, start);
        Assert.AreEqual(0xE, mp3[start + 2] >> 4);
        Assert.AreEqual(0, (mp3[start + 2] >> 2) & 3);
    }

    // One second of a 440 Hz tone in a 16-bit mono WAV file.
    private static string CreateTone(string path)
    {
        const int rate = 44100;
        using BinaryWriter writer = new(File.Create(path));
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + (rate * 2));
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(rate * 2);
        for (int sample = 0; sample < rate; sample++)
        {
            writer.Write((short)(Math.Sin(2 * Math.PI * 440 * sample / rate) * 20000));
        }

        return path;
    }
}
