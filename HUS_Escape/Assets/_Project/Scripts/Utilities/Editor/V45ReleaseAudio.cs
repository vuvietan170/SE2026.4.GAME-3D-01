using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Use local, documented CC0 recordings while compiling a distributable player.</summary>
internal sealed class V45ReleaseAudio : IDisposable
{
    private const string Catalog = "Assets/_Project/Resources/V40Audio/";
    private const string Recordings = "Assets/_Project/Audio/Recordings/";
    private readonly Dictionary<string,string> originals = new();
    private readonly string backup;

    private V45ReleaseAudio(string backupPath) => backup = Path.GetFullPath(backupPath);

    internal static V45ReleaseAudio Prepare(string backupPath)
    {
        var audio = new V45ReleaseAudio(backupPath);
        try
        {
            audio.Replace("Dog_Bark.wav", Recordings+"RealBark.mp3", 1.2f, .84f);
            audio.Replace("Door_Close_Real.wav", Recordings+"DoorClose.ogg", 1.45f, .82f);
            audio.Replace("Door_Open_Real.wav", Recordings+"DoorOpen.mp3", 1.45f, .69f);
            audio.Replace("Door_Locked.wav", Catalog+"PuzzleKnock.wav", .25f, .66f);
            audio.Replace("Guard_Alert.wav", Catalog+"PuzzleKnock.wav", .39f, .73f);
            audio.Replace("Item_Pickup.wav", Recordings+"Concrete02.ogg", .18f, .52f);
            audio.Replace("Jump.wav", Recordings+"Concrete04.ogg", .34f, .70f);
            audio.Replace("Land.wav", Recordings+"Concrete06.ogg", .42f, .84f);
            audio.Replace("UI_Click.wav", Catalog+"PuzzleKnock.wav", .10f, .29f);
            int variety = 0;
            foreach (var path in Directory.GetFiles(Catalog+"Footsteps", "*.wav").OrderBy(path => path))
            {
                string clip = Recordings+$"Concrete{1 + variety++ % 6:00}.ogg";
                audio.Replace("Footsteps/"+Path.GetFileName(path), clip, .55f, .84f);
            }
            audio.Stash("Sources.txt");
            File.WriteAllText(Catalog+"Sources.txt",
                "V45 uses edited local CC0 recordings: GboxMikeFozzy (concrete footsteps), kwahmah_02 (dog bark), " +
                "StarNinjas (door close), sinny (door open), ndhfilms (knock), and AbuNijmeh (heavy breathing). " +
                "See ThirdPartyNotices.txt.\n");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return audio;
        }
        catch
        {
            audio.Dispose();
            throw;
        }
    }

    private void Stash(string sibling)
    {
        string from = Catalog+sibling;
        string to = Path.Combine(backup,sibling);
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        File.Copy(from,to,true);
        originals.Add(from,to);
    }

    private void Replace(string sibling,string asset,float duration,float gain)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(asset);
        if (!clip || clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData())
            throw new IOException("Cannot read licensed audio: " + asset);
        int channels = clip.channels;
        int frames = Mathf.Min(clip.samples,Mathf.RoundToInt(duration*clip.frequency));
        float[] samples = new float[frames*channels];
        if (frames < 8 || !clip.GetData(samples,0) || samples.All(v => Mathf.Abs(v) < .0001f))
            throw new IOException("Decoded audio is empty: " + asset);
        Stash(sibling);
        using var file = new BinaryWriter(File.Create(Catalog+sibling));
        void Tag(string value) => file.Write(System.Text.Encoding.ASCII.GetBytes(value));
        Tag("RIFF"); file.Write(36+frames*2); Tag("WAVE"); Tag("fmt ");
        file.Write(16); file.Write((short)1); file.Write((short)1);
        file.Write(clip.frequency); file.Write(clip.frequency*2); file.Write((short)2); file.Write((short)16);
        Tag("data"); file.Write(frames*2);
        int fade = Mathf.Max(1,Mathf.RoundToInt(clip.frequency*.025f));
        for (int i=0;i<frames;i++)
        {
            float sample = 0;
            for (int channel=0;channel<channels;channel++) sample += samples[i*channels+channel];
            float tail = Mathf.Clamp01((frames-1-i)/(float)fade);
            file.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample * gain * tail / channels,-1f,1f)*32767));
        }
    }

    public void Dispose()
    {
        foreach (var item in originals) File.Copy(item.Value,item.Key,true);
        originals.Clear();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }
}
