using System;
using UnityEngine;

// Club music. If `track` is set (an imported song) it plays that as background music, looping; otherwise it plays
// a loop synthesised in code (kick on every beat, off-beat hi-hat, bass line, chord stab).
// Either way it exposes the beat (bpm + beatOffset) so the lights can change colour and pulse in time.
[RequireComponent(typeof(AudioSource))]
public class ClubMusic : MonoBehaviour
{
    [Tooltip("Song to play. Leave empty to use the synthesised loop.")]
    public AudioClip track;
    public float bpm = 118f;
    [Tooltip("Seconds from the start of the track to its first beat.")]
    public float beatOffset = 0f;
    [Range(0f, 1f)] public float volume = 0.6f;
    [Tooltip("Start the music (and with it the lights and dancing) as soon as Play starts; E still toggles it")]
    public bool playOnStart = true;
    AudioLowPassFilter lowPass;
    public bool playing { get; private set; }
    public event Action<int> OnBeat;           // beat index since start
    public float BeatPhase => playing ? (float)(Mathf.Repeat((float)((SongTime - beatOffset) * bpm / 60.0), 1f)) : 0f;
    // beats since the first beat, as a continuous number (for dancers); 0 while stopped
    public double Beats => playing ? (SongTime - beatOffset) * bpm / 60.0 : 0.0;
    // Song position. While a clip is being recorded frame by frame (Time.captureFramerate > 0) the game runs slower than
    // real time but the audio does not, so the beat follows game time instead; otherwise the recording looks sped up.
    double SongTime => Time.captureFramerate > 0 ? Time.timeAsDouble - startGameTime
                     : src && src.clip ? (double)src.timeSamples / src.clip.frequency : AudioSettings.dspTime - startDsp;
    double startGameTime;

    AudioSource src;
    double startDsp;
    int lastBeat = -1;
    const int Rate = 44100;

    void Awake()
    {
        src = GetComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = track ? 0f : 0.6f;   // a song plays as 2D background music
        src.clip = track ? track : MakeLoop();
    }

    void Start() { if (playOnStart) Play(); }

    public void Play()
    {
        if (playing) return;
        src.volume = volume;
        startDsp = AudioSettings.dspTime + 0.05;
        startGameTime = Time.timeAsDouble;
        src.PlayScheduled(startDsp);
        playing = true;
        lastBeat = -1;
    }

    // level from outside the club (CaveDoor): gain on top of `volume`, and a low-pass cutoff for the muffled sound
    public void SetLevel(float gain, float cutoffHz)
    {
        if (!src) return;
        src.volume = volume * gain;
        if (!lowPass) lowPass = GetComponent<AudioLowPassFilter>();
        if (!lowPass) lowPass = gameObject.AddComponent<AudioLowPassFilter>();
        lowPass.cutoffFrequency = cutoffHz;
    }

    public void Stop() { src.Stop(); playing = false; }
    public void Toggle() { if (playing) Stop(); else Play(); }

    void Update()
    {
        if (!playing) return;
        // beat from the playback position, so it stays in sync when the song loops
        int beat = (int)System.Math.Floor((SongTime - beatOffset) * bpm / 60.0);
        if (beat != lastBeat && beat >= 0) { lastBeat = beat; OnBeat?.Invoke(beat); }
    }

    AudioClip MakeLoop()
    {
        float spb = 60f / bpm;                       // seconds per beat
        int beats = 16;
        int n = Mathf.RoundToInt(spb * beats * Rate);
        var data = new float[n];
        float[] bassNotes = { 55f, 55f, 65.41f, 49f };   // A1, A1, C2, G1 (one per bar)
        for (int s = 0; s < n; s++)
        {
            float t = (float)s / Rate;
            float bt = t / spb;                     // time in beats
            int beat = (int)bt;
            float inBeat = (bt - beat) * spb;       // seconds since the beat
            float sample = 0f;
            // kick: falling sine burst
            float kf = 45f + 120f * Mathf.Exp(-inBeat * 30f);
            sample += Mathf.Sin(2f * Mathf.PI * kf * inBeat) * Mathf.Exp(-inBeat * 9f) * 0.9f;
            // hi-hat on the off-beat: hashed noise
            float off = (bt + 0.5f) % 1f * spb;
            float noise = (Mathf.Sin(s * 12.9898f) * 43758.5453f) % 1f;
            sample += noise * Mathf.Exp(-off * 60f) * 0.18f;
            // bass: square-ish on the 8ths
            float bassF = bassNotes[(beat / 4) % 4];
            float eighth = (bt * 2f) % 1f * spb * 0.5f;
            sample += Mathf.Sign(Mathf.Sin(2f * Mathf.PI * bassF * t)) * Mathf.Exp(-eighth * 6f) * 0.12f;
            // chord stab every second beat
            if (beat % 2 == 1)
            {
                float env = Mathf.Exp(-inBeat * 5f) * 0.07f;
                sample += (Mathf.Sin(2f * Mathf.PI * 220f * t) + Mathf.Sin(2f * Mathf.PI * 261.6f * t) + Mathf.Sin(2f * Mathf.PI * 329.6f * t)) * env;
            }
            data[s] = Mathf.Clamp(sample, -1f, 1f) * 0.8f;
        }
        var clip = AudioClip.Create("AcornClubLoop", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
