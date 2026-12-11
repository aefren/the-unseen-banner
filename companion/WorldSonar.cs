using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace TheUnseenBanner.Companion
{
    /// <summary>
    /// Ambient positional audio for the world map: one recorded cue per settlement,
    /// per allied party and per hostile party in range, repeated at a cadence the
    /// player chooses and placed left/right by where the thing actually lies.
    ///
    /// It deliberately does NOT share CombatSonar's playback path. PlaySound owns a
    /// single slot: a new call cuts the previous one off, so a hostile ping four times
    /// a second would chop the tail off every settlement cue, and either class calling
    /// PlaySound(NULL) would silence the other — including the Ctrl+F1 sound tutorial,
    /// which is reachable from the world map. This class therefore opens a waveOut
    /// stream of its own and mixes every voice into it, which is also the only way
    /// several elements can sound at once from different directions.
    ///
    /// Squirrel owns WHAT is out there (fog of war, which parties count as allied, how
    /// many of each to send) and WHETHER each category is on; the cadence and every
    /// audible decision are owned here. The scene arrives as a heartbeat about once a
    /// second, so staleness alone silences the map when the game stops sending —
    /// leaving for a town, a battle or the main menu needs no goodbye message to
    /// arrive intact.
    /// </summary>
    internal static class WorldSonar
    {
        private const int SampleRate = 48_000;
        private const int ChannelCount = 2;
        private const int BlockFrames = 1_024;       // ~21 ms per buffer
        private const int BlockCount = 4;            // ~85 ms of slack against a stutter
        private const int WaveMapper = -1;
        private const int WhdrDone = 0x00000001;
        private const short FormatPcm = 1;

        private static readonly object Sync = new();
        private static readonly string[] CategoryNames =
            { "settlement", "location", "allied", "hostile", "battle", "company" };

        private static WorldSonarSettings _settings = new();
        private static readonly Dictionary<string, double[]> Samples = new();
        private static readonly Dictionary<string, Category> Categories = new();
        private static readonly List<Voice> Voices = new();

        private static Thread? _mixer;
        private static volatile bool _running;
        private static DateTime _lastScene = DateTime.MinValue;
        /// <summary>When the last focus cue was fired. Its own clock, not the scene's:
        /// a cue must be able to sound while the ambient sonar is switched off, and it
        /// must not keep a stale scene breathing.</summary>
        private static DateTime _lastCue = DateTime.MinValue;
        private static bool _ready;
        private static bool _failureReported;

        /// <summary>One category of the scene as it currently stands: whether the
        /// player wants it, how often it repeats, and where its elements are. The
        /// cadence is kept in samples so the mixer never consults a clock.</summary>
        private sealed class Category
        {
            internal bool Enabled;
            internal int IntervalSamples = SampleRate;
            internal Element[] Elements = Array.Empty<Element>();
            internal long NextDueSample;

            /// <summary>Which slice of its own period this category beats on. They all
            /// default to the same cadence, so without this they would land on the same
            /// sample every beat for the whole session and fuse into one wide ping
            /// instead of sounds a player can tell apart.</summary>
            internal int PhaseIndex;

            internal long PhaseOffset =>
                IntervalSamples * PhaseIndex / Math.Max(1, CategoryNames.Length);
        }

        private readonly record struct Element(int Dx, int Dy, double Distance);

        /// <summary>A cue being played. Rate is the playback speed that carries the
        /// north/south offset: reading the recording faster raises it.</summary>
        private sealed class Voice
        {
            internal double[] Sample = Array.Empty<double>();
            internal double Position;
            internal double Rate = 1.0;
            internal double LeftGain;
            internal double RightGain;
            internal int Delay;
            /// <summary>A focus cue rather than a scene ping, so the next focus can
            /// silence it without touching the ambient pings around it.</summary>
            internal bool IsCue;
        }

        internal static void Init(string configPath)
        {
            lock (Sync)
            {
                _settings = WorldSonarSettings.Load(configPath);
                string folder = Path.IsPathRooted(_settings.SoundsFolder)
                    ? _settings.SoundsFolder
                    : Path.Combine(
                        Path.GetDirectoryName(configPath) ?? AppContext.BaseDirectory,
                        _settings.SoundsFolder);

                Samples.Clear();
                Load(folder, "settlement", _settings.SettlementSample);
                Load(folder, "location", _settings.LocationSample);
                Load(folder, "allied", _settings.AlliedSample);
                Load(folder, "hostile", _settings.HostileSample);
                // A battle between two parties on the map: one cue per fight, placed on
                // the nearest of its parties, for the swords vanilla draws over them.
                Load(folder, "battle", _settings.BattleSample);
                // The player's own company, pinged only while the map explorer's cursor
                // is away from it. Its own cue because sharing the allied one made the
                // anchor indistinguishable from a fifth ally in play.
                Load(folder, "company", _settings.CompanySample);
                // Not a scene category (it is absent from CategoryNames on purpose):
                // just a sample the focus cue borrows the mixer to place.
                Load(folder, "selected", _settings.SelectedSample);

                Categories.Clear();
                for (int i = 0; i < CategoryNames.Length; i++)
                    Categories[CategoryNames[i]] = new Category { PhaseIndex = i };

                _ready = OperatingSystem.IsWindows() && _settings.Enabled
                    && Samples.Count > 0;
                _failureReported = false;

                if (!_settings.Enabled)
                    Console.WriteLine("[WorldSonar] Disabled in sonar.json.");
                else if (!OperatingSystem.IsWindows())
                    Console.WriteLine("[WorldSonar] Positional audio requires Windows.");
                else if (Samples.Count == 0)
                    Console.WriteLine("[WorldSonar] No cue could be read; map audio is off.");
                else
                    Console.WriteLine(
                        $"[WorldSonar] Ready. {Samples.Count} cues, " +
                        $"pan {_settings.PanPerTile:0.##} per tile, " +
                        $"{_settings.SemitonesPerTile:0.##} semitones per tile " +
                        $"up to {_settings.MaximumSemitones:0.#}.");
            }
        }

        private static void Load(string folder, string key, string file)
        {
            if (string.IsNullOrWhiteSpace(file)) return;
            string path = Path.IsPathRooted(file) ? file : Path.Combine(folder, file);
            if (!File.Exists(path))
            {
                Console.WriteLine($"[WorldSonar] Cue '{path}' not found; {key} stays silent.");
                return;
            }

            try
            {
                double[] mono = WaveFile.ReadMono(path, SampleRate);
                if (mono.Length == 0) throw new InvalidDataException("no audio in the file.");
                Samples[key] = mono;
                Console.WriteLine(
                    $"[WorldSonar] Cue '{Path.GetFileName(path)}' loaded for {key}, " +
                    $"{mono.Length * 1000.0 / SampleRate:0} ms.");
            }
            catch (Exception e)
            {
                Console.WriteLine(
                    $"[WorldSonar] Could not read '{path}'; {key} stays silent. {e.Message}");
            }
        }

        /// <param name="scene">
        /// <c>off</c>, or the three categories separated by <c>;</c>, each written
        /// <c>name:enabled:intervalMs:dx/dy,dx/dy,...</c>. Offsets are signed tile
        /// counts from the company, positive meaning east and north, and the element
        /// list may be empty. A category the mod does not send keeps whatever it had,
        /// so a shorter scene from an older mod never turns into a malformed one.
        /// </param>
        internal static void Apply(string scene)
        {
            if (string.Equals(scene, "off", StringComparison.Ordinal))
            {
                Stop();
                return;
            }

            bool wanted;
            lock (Sync)
            {
                if (!_ready) return;
                Parse(scene);
                _lastScene = DateTime.UtcNow;
                wanted = Categories.Values.Any(c => c.Enabled && c.Elements.Length > 0);
            }

            if (wanted) Start();
            else Stop();
        }

        private static void Parse(string scene)
        {
            foreach (string part in scene.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] fields = part.Split(':');
                if (fields.Length < 3) continue;
                if (!Categories.TryGetValue(fields[0], out Category? category)) continue;
                if (!Samples.ContainsKey(fields[0])) continue;

                bool enabled = fields[1] == "1";
                if (!int.TryParse(fields[2], NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out int intervalMs))
                {
                    continue;
                }

                int interval = Math.Max(1, (int)Math.Round(
                    Math.Clamp(intervalMs, _settings.MinimumIntervalMilliseconds,
                        _settings.MaximumIntervalMilliseconds) * SampleRate / 1000.0));

                // Changing the cadence restarts the beat; repeating the same numbers
                // must not, or every heartbeat would stutter the category it describes.
                if (category.IntervalSamples != interval)
                {
                    category.IntervalSamples = interval;
                    category.NextDueSample = 0;
                }

                if (!enabled && category.Enabled) category.NextDueSample = 0;
                category.Enabled = enabled;
                category.Elements = ParseElements(fields.Length > 3 ? fields[3] : "");
            }
        }

        private static Element[] ParseElements(string text)
        {
            if (text.Length == 0) return Array.Empty<Element>();

            var elements = new List<Element>();
            foreach (string item in text.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = item.Split('/');
                if (pair.Length != 2) continue;
                if (!int.TryParse(pair[0], NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out int dx)) continue;
                if (!int.TryParse(pair[1], NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out int dy)) continue;
                if (dx is < -512 or > 512 || dy is < -512 or > 512) continue;

                elements.Add(new Element(dx, dy,
                    Math.Sqrt(dx * (double)dx + dy * (double)dy)));
                if (elements.Count >= _settings.MaximumVoices) break;
            }

            return elements.ToArray();
        }

        internal static void Stop()
        {
            Thread? mixer;
            lock (Sync)
            {
                _running = false;
                mixer = _mixer;
                _mixer = null;
                _lastScene = DateTime.MinValue;
                foreach (Category category in Categories.Values) category.NextDueSample = 0;
            }

            // Outside the lock: the mixer takes it on every block.
            try { mixer?.Join(500); } catch { /* nothing to wait for */ }
            lock (Sync) Voices.Clear();
        }

        internal static void Shutdown()
        {
            Stop();
            lock (Sync)
            {
                _ready = false;
                Samples.Clear();
            }
        }

        private static void Start()
        {
            lock (Sync)
            {
                if (!_ready || _running) return;

                // The mixer counts from zero, so a cadence left over from a previous
                // run would point far into its future and silence that category for as
                // long as it took the clock to catch up. The thread can end on its own
                // (a stale scene), so this cannot be left to Stop alone.
                foreach (Category category in Categories.Values)
                    category.NextDueSample = category.PhaseOffset;
                Voices.Clear();
                _running = true;
                _mixer = new Thread(MixerLoop)
                {
                    IsBackground = true,
                    Name = "UnseenBanner world sonar",
                    // Audio feeding a 21 ms buffer cannot wait behind the log tail.
                    Priority = ThreadPriority.AboveNormal
                };
                _mixer.Start();
            }
        }

        private static void Disable(string reason)
        {
            _ready = false;
            _running = false;
            if (_failureReported) return;
            _failureReported = true;
            Console.WriteLine($"[WorldSonar] Audio failed; map sonar disabled. {reason}");
        }

        // ---- playback -------------------------------------------------------

        private sealed class Block
        {
            internal IntPtr Header;
            internal IntPtr Data;
            internal bool Queued;
        }

        private static void MixerLoop()
        {
            IntPtr device = IntPtr.Zero;
            var blocks = new List<Block>();
            var left = new double[BlockFrames];
            var right = new double[BlockFrames];
            var pcm = new byte[BlockFrames * ChannelCount * sizeof(short)];
            long clock = 0;

            try
            {
                var format = new WaveFormatEx
                {
                    wFormatTag = FormatPcm,
                    nChannels = ChannelCount,
                    nSamplesPerSec = SampleRate,
                    nAvgBytesPerSec = SampleRate * ChannelCount * sizeof(short),
                    nBlockAlign = ChannelCount * sizeof(short),
                    wBitsPerSample = 16,
                    cbSize = 0
                };

                int opened = waveOutOpen(out device, WaveMapper, ref format,
                    IntPtr.Zero, IntPtr.Zero, 0);
                if (opened != 0)
                {
                    lock (Sync) Disable($"waveOutOpen returned {opened}.");
                    return;
                }

                for (int i = 0; i < BlockCount; i++) blocks.Add(CreateBlock(device, pcm.Length));
                Console.WriteLine("[WorldSonar] Stream open.");

                while (_running)
                {
                    bool wrote = false;
                    foreach (Block block in blocks)
                    {
                        if (!_running) break;
                        if (block.Queued)
                        {
                            var queued = Marshal.PtrToStructure<WaveHdr>(block.Header);
                            if ((queued.dwFlags & WhdrDone) == 0) continue;
                            block.Queued = false;
                        }

                        if (!FillBlock(left, right, clock)) return;
                        clock += BlockFrames;
                        Encode(left, right, pcm);
                        Marshal.Copy(pcm, 0, block.Data, pcm.Length);

                        int written = waveOutWrite(device, block.Header,
                            Marshal.SizeOf<WaveHdr>());
                        if (written != 0)
                        {
                            lock (Sync) Disable($"waveOutWrite returned {written}.");
                            return;
                        }

                        block.Queued = true;
                        wrote = true;
                    }

                    // Every buffer is still playing: nothing to do for about one block.
                    if (!wrote) Thread.Sleep(5);
                }
            }
            catch (Exception e)
            {
                lock (Sync) Disable(e.Message);
            }
            finally
            {
                _running = false;
                try
                {
                    if (device != IntPtr.Zero) waveOutReset(device);
                    foreach (Block block in blocks)
                    {
                        if (device != IntPtr.Zero)
                        {
                            waveOutUnprepareHeader(device, block.Header,
                                Marshal.SizeOf<WaveHdr>());
                        }

                        Marshal.FreeHGlobal(block.Data);
                        Marshal.FreeHGlobal(block.Header);
                    }

                    if (device != IntPtr.Zero) waveOutClose(device);
                }
                catch
                {
                    // Audio is optional, and this runs on the way out of a thread that
                    // may already be unwinding from a failure. Never take the companion
                    // down over a device that is going away anyway.
                }
            }
        }

        private static Block CreateBlock(IntPtr device, int bytes)
        {
            var block = new Block
            {
                Data = Marshal.AllocHGlobal(bytes),
                Header = Marshal.AllocHGlobal(Marshal.SizeOf<WaveHdr>())
            };

            var header = new WaveHdr { lpData = block.Data, dwBufferLength = bytes };
            Marshal.StructureToPtr(header, block.Header, false);
            waveOutPrepareHeader(device, block.Header, Marshal.SizeOf<WaveHdr>());
            return block;
        }

        /// <summary>Schedule whatever falls due inside this block, then mix every live
        /// voice into it. False means the scene has gone stale and the stream should
        /// close — which is how leaving the map silences this without the mod having to
        /// say goodbye.</summary>
        private static bool FillBlock(double[] left, double[] right, long clock)
        {
            Array.Clear(left);
            Array.Clear(right);

            lock (Sync)
            {
                if (!_ready) return false;
                DateTime now = DateTime.UtcNow;
                bool sceneLive = (now - _lastScene).TotalMilliseconds
                    <= _settings.SceneTimeoutMilliseconds;
                bool cueLive = (now - _lastCue).TotalMilliseconds
                    <= _settings.SceneTimeoutMilliseconds;
                // A focus cue keeps the mixer awake on its own, so L still places a row
                // with the ambient sonar silenced; a stale scene stops spawning pings
                // all the same, so the cue never resurrects a map the mod stopped
                // describing.
                if (!sceneLive && !cueLive) return false;

                foreach (KeyValuePair<string, Category> entry in Categories)
                {
                    if (!sceneLive) break;
                    Category category = entry.Value;
                    if (!category.Enabled || category.Elements.Length == 0) continue;
                    if (!Samples.TryGetValue(entry.Key, out double[]? sample)) continue;

                    if (category.NextDueSample < clock)
                        category.NextDueSample = clock + category.PhaseOffset;
                    while (category.NextDueSample < clock + BlockFrames)
                    {
                        int delay = (int)(category.NextDueSample - clock);
                        // Spread the elements of one category instead of firing them
                        // together: four cues starting on the same sample fuse into one
                        // smeared ping with a wide image, which is the opposite of
                        // telling the player where each of them is. Nearest first, so
                        // the closest thing is also the first thing heard.
                        int stagger = Math.Min(_settings.ElementStaggerSamples,
                            category.IntervalSamples
                                / Math.Max(1, category.Elements.Length));
                        for (int i = 0; i < category.Elements.Length; i++)
                            Spawn(entry.Key, sample, category.Elements[i],
                                delay + i * stagger);
                        category.NextDueSample += category.IntervalSamples;
                    }
                }

                for (int i = Voices.Count - 1; i >= 0; i--)
                    if (!Render(Voices[i], left, right)) Voices.RemoveAt(i);
            }

            return true;
        }

        private static void Spawn(string category, double[] sample, Element element,
            int delay, bool isCue = false)
        {
            if (Voices.Count >= _settings.MaximumVoices) return;

            double pan = Math.Clamp(element.Dx * _settings.PanPerTile, -1.0, 1.0);
            double angle = (pan + 1.0) * Math.PI / 4.0;
            double semitones = Math.Clamp(element.Dy * _settings.SemitonesPerTile,
                -_settings.MaximumSemitones, _settings.MaximumSemitones);
            double gain = _settings.Volume * CategoryGain(category) * Math.Max(
                _settings.MinimumDistanceGain,
                1.0 / (1.0 + element.Distance * _settings.DistanceFalloffPerTile));

            Voices.Add(new Voice
            {
                Sample = sample,
                Position = 0.0,
                Rate = Math.Pow(2.0, semitones / 12.0),
                LeftGain = Math.Cos(angle) * gain,
                RightGain = Math.Sin(angle) * gain,
                Delay = delay,
                IsCue = isCue
            });
        }

        /// <summary>Place the radar row that L has just focused: one shot of the
        /// selected cue, panned and transposed by the same arithmetic the ambient pings
        /// use, so a row heard at two o'clock sits exactly where its ping sits.
        ///
        /// Last focus wins, like the battlefield cursor: a held L sweeping the list
        /// replaces its own cue instead of stacking a dozen of them. Only the cue is
        /// dropped, never the scene pings playing around it.</summary>
        /// <param name="position">"dx/dy" in whole tiles from the sonar's origin,
        /// positive east and north — the same frame the scene elements use. An
        /// optional third field names a scene category ("dx/dy/hostile") whose cue is
        /// played instead of the selected one: the Ctrl+F1 sound tutorial auditions
        /// the map's sounds this way, through the same mixer and gain as the scene.</param>
        internal static void PlayCue(string position)
        {
            string[] parts = position.Split('/');
            if (parts.Length < 2) return;
            if (!int.TryParse(parts[0], NumberStyles.Integer,
                CultureInfo.InvariantCulture, out int dx)) return;
            if (!int.TryParse(parts[1], NumberStyles.Integer,
                CultureInfo.InvariantCulture, out int dy)) return;
            if (dx is < -512 or > 512 || dy is < -512 or > 512) return;

            string key = "selected";
            if (parts.Length > 2)
            {
                if (parts[2] != "selected" && Array.IndexOf(CategoryNames, parts[2]) < 0)
                    return;
                key = parts[2];
            }

            lock (Sync)
            {
                if (!_ready || !Samples.ContainsKey(key)) return;
                // Set before the mixer is armed, because the thread reads it on its very
                // first block to decide whether it has anything to stay alive for.
                _lastCue = DateTime.UtcNow;
            }

            // Armed BEFORE the voice is queued, never after. Start clears the voice list
            // as it spins the thread up - harmless for a scene, which re-spawns its
            // pings every cadence, fatal for a one-shot that would be thrown away before
            // its first sample. Outside the lock, as Apply does it: Start takes the same
            // one, and a mixer already running makes this a no-op.
            Start();

            lock (Sync)
            {
                if (!_ready) return;
                if (!Samples.TryGetValue(key, out double[]? sample)) return;

                // Last focus wins: drop our own previous cue and nothing else.
                Voices.RemoveAll(v => v.IsCue);
                Spawn(key, sample,
                    new Element(dx, dy, Math.Sqrt(dx * (double)dx + dy * (double)dy)),
                    0, true);
            }
        }

        private static double CategoryGain(string category)
        {
            return category switch
            {
                "settlement" => _settings.SettlementGain,
                "location" => _settings.LocationGain,
                "allied" => _settings.AlliedGain,
                "battle" => _settings.BattleGain,
                "company" => _settings.CompanyGain,
                "selected" => _settings.SelectedGain,
                _ => _settings.HostileGain
            };
        }

        /// <summary>Mix one voice into the block. False once it has run out of
        /// recording. Linear interpolation between neighbouring frames: these are short
        /// hand-made cues shifted by a few semitones at most, and a windowed-sinc
        /// reader would be precision nobody can hear.</summary>
        private static bool Render(Voice voice, double[] left, double[] right)
        {
            for (int i = 0; i < left.Length; i++)
            {
                if (voice.Delay > 0)
                {
                    voice.Delay--;
                    continue;
                }

                int index = (int)voice.Position;
                if (index >= voice.Sample.Length - 1) return false;

                double fraction = voice.Position - index;
                double value = voice.Sample[index] * (1.0 - fraction)
                    + voice.Sample[index + 1] * fraction;
                left[i] += value * voice.LeftGain;
                right[i] += value * voice.RightGain;
                voice.Position += voice.Rate;
            }

            return true;
        }

        private static void Encode(double[] left, double[] right, byte[] pcm)
        {
            int offset = 0;
            for (int i = 0; i < left.Length; i++)
            {
                WriteSample(pcm, ref offset, left[i]);
                WriteSample(pcm, ref offset, right[i]);
            }
        }

        private static void WriteSample(byte[] pcm, ref int offset, double value)
        {
            // Soft limiting, not clipping. Several cues can land close together and sum
            // past full scale; tanh is all but linear while they do not, and bends
            // rather than shatters when they do. A hard clamp here was audible as
            // crackle on a crowded stretch of map.
            short sample = (short)Math.Round(
                Math.Clamp(Math.Tanh(value), -1.0, 1.0) * short.MaxValue);
            pcm[offset++] = (byte)(sample & 0xFF);
            pcm[offset++] = (byte)((sample >> 8) & 0xFF);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveFormatEx
        {
            public short wFormatTag;
            public short nChannels;
            public int nSamplesPerSec;
            public int nAvgBytesPerSec;
            public short nBlockAlign;
            public short wBitsPerSample;
            public short cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHdr
        {
            public IntPtr lpData;
            public int dwBufferLength;
            public int dwBytesRecorded;
            public IntPtr dwUser;
            public int dwFlags;
            public int dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr device, int deviceId,
            ref WaveFormatEx format, IntPtr callback, IntPtr instance, int flags);

        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr device, IntPtr header, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr device, IntPtr header, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr device, IntPtr header, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr device);

        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr device);

        /// <summary>The world sonar's half of sonar.json. Its own view of the same file
        /// rather than a second one: the combat settings deserialize from it too, and
        /// each side simply ignores the other's keys.</summary>
        private sealed class WorldSonarSettings
        {
            public bool WorldEnabled { get; set; } = true;
            public string SoundsFolder { get; set; } = "sounds";

            public string WorldSettlementSample { get; set; } = "settlement.wav";
            public string WorldLocationSample { get; set; } = "locations.wav";
            public string WorldAlliedSample { get; set; } = "allied.wav";
            public string WorldHostileSample { get; set; } = "hostile.wav";
            public string WorldBattleSample { get; set; } = "battle.wav";
            public string WorldCompanySample { get; set; } = "company.wav";
            public string WorldSelectedSample { get; set; } = "selected.wav";

            public double WorldVolume { get; set; } = 0.55;
            public double WorldSettlementGain { get; set; } = 0.9;
            public double WorldLocationGain { get; set; } = 0.9;
            public double WorldAlliedGain { get; set; } = 1.0;
            public double WorldHostileGain { get; set; } = 1.0;
            public double WorldBattleGain { get; set; } = 1.0;
            public double WorldCompanyGain { get; set; } = 1.0;
            public double WorldSelectedGain { get; set; } = 1.0;

            /// <summary>Pan per tile east or west. An eighth means the cue is hard over
            /// at eight tiles, which is about as far as the map is read at once.
            /// </summary>
            public double WorldPanPerTile { get; set; } = 0.12;

            /// <summary>North/south, carried by playback speed. Deliberately gentler
            /// than the battlefield's three semitones a tile: a settlement nine tiles
            /// north would otherwise arrive two octaves up and stop being the same
            /// sound.</summary>
            public double WorldSemitonesPerTile { get; set; } = 0.8;
            public double WorldMaximumSemitones { get; set; } = 7.0;

            /// <summary>Distance is told by loudness. The floor keeps the farthest
            /// element audible instead of fading into nothing, because the sonar is
            /// there to say something is out that way at all.</summary>
            public double WorldDistanceFalloffPerTile { get; set; } = 0.08;
            public double WorldMinimumDistanceGain { get; set; } = 0.25;

            /// <summary>A ceiling on how many cues may sound at once, whatever the mod
            /// sends. It is the protection against a cadence of 250 ms over a crowded
            /// stretch of map turning into noise.</summary>
            public int WorldMaximumVoices { get; set; } = 24;

            /// <summary>Gap between two elements of the same category. Capped by the
            /// category's own period, so a fast cadence over a crowded map tightens the
            /// spread instead of running past its next beat.</summary>
            public int WorldElementStaggerMilliseconds { get; set; } = 250;

            public int WorldMinimumIntervalMilliseconds { get; set; } = 250;
            public int WorldMaximumIntervalMilliseconds { get; set; } = 5_000;

            /// <summary>Silence the map if the mod stops describing it. The mod sends a
            /// heartbeat about once a second, so this covers a dropped message without
            /// leaving a loop running over a town screen or a battle.</summary>
            public int WorldSceneTimeoutMilliseconds { get; set; } = 2_500;

            internal bool Enabled => WorldEnabled;
            internal string SettlementSample => WorldSettlementSample;
            internal string LocationSample => WorldLocationSample;
            internal string AlliedSample => WorldAlliedSample;
            internal string HostileSample => WorldHostileSample;
            internal string BattleSample => WorldBattleSample;
            internal string CompanySample => WorldCompanySample;
            internal string SelectedSample => WorldSelectedSample;
            internal double Volume => WorldVolume;
            internal double SettlementGain => WorldSettlementGain;
            internal double LocationGain => WorldLocationGain;
            internal double AlliedGain => WorldAlliedGain;
            internal double CompanyGain => WorldCompanyGain;
            internal double SelectedGain => WorldSelectedGain;
            internal double HostileGain => WorldHostileGain;
            internal double BattleGain => WorldBattleGain;
            internal double PanPerTile => WorldPanPerTile;
            internal double SemitonesPerTile => WorldSemitonesPerTile;
            internal double MaximumSemitones => WorldMaximumSemitones;
            internal double DistanceFalloffPerTile => WorldDistanceFalloffPerTile;
            internal double MinimumDistanceGain => WorldMinimumDistanceGain;
            internal int MaximumVoices => WorldMaximumVoices;
            internal int ElementStaggerSamples =>
                (int)Math.Round(WorldElementStaggerMilliseconds * SampleRate / 1000.0);
            internal int MinimumIntervalMilliseconds => WorldMinimumIntervalMilliseconds;
            internal int MaximumIntervalMilliseconds => WorldMaximumIntervalMilliseconds;
            internal int SceneTimeoutMilliseconds => WorldSceneTimeoutMilliseconds;

            internal static WorldSonarSettings Load(string path)
            {
                var defaults = new WorldSonarSettings();
                try
                {
                    if (!File.Exists(path))
                    {
                        defaults.Normalize();
                        return defaults;
                    }

                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        ReadCommentHandling = JsonCommentHandling.Skip,
                        AllowTrailingCommas = true,
                    };
                    WorldSonarSettings loaded =
                        JsonSerializer.Deserialize<WorldSonarSettings>(
                            File.ReadAllText(path), options) ?? defaults;
                    loaded.Normalize();
                    return loaded;
                }
                catch (Exception e)
                {
                    Console.WriteLine(
                        $"[WorldSonar] Could not read '{path}'; using defaults. {e.Message}");
                    defaults.Normalize();
                    return defaults;
                }
            }

            private void Normalize()
            {
                WorldVolume = Math.Clamp(WorldVolume, 0.0, 1.0);
                WorldSettlementGain = Math.Clamp(WorldSettlementGain, 0.0, 2.0);
                WorldLocationGain = Math.Clamp(WorldLocationGain, 0.0, 2.0);
                WorldAlliedGain = Math.Clamp(WorldAlliedGain, 0.0, 2.0);
                WorldHostileGain = Math.Clamp(WorldHostileGain, 0.0, 2.0);
                WorldBattleGain = Math.Clamp(WorldBattleGain, 0.0, 2.0);
                WorldCompanyGain = Math.Clamp(WorldCompanyGain, 0.0, 2.0);
                WorldSelectedGain = Math.Clamp(WorldSelectedGain, 0.0, 2.0);
                WorldPanPerTile = Math.Clamp(WorldPanPerTile, 0.0, 1.0);
                WorldSemitonesPerTile = Math.Clamp(WorldSemitonesPerTile, 0.0, 6.0);
                WorldMaximumSemitones = Math.Clamp(WorldMaximumSemitones, 0.0, 24.0);
                WorldDistanceFalloffPerTile = Math.Clamp(
                    WorldDistanceFalloffPerTile, 0.0, 1.0);
                WorldMinimumDistanceGain = Math.Clamp(WorldMinimumDistanceGain, 0.0, 1.0);
                WorldMaximumVoices = Math.Clamp(WorldMaximumVoices, 1, 64);
                WorldElementStaggerMilliseconds = Math.Clamp(
                    WorldElementStaggerMilliseconds, 0, 2_000);
                WorldMinimumIntervalMilliseconds = Math.Clamp(
                    WorldMinimumIntervalMilliseconds, 50, 60_000);
                WorldMaximumIntervalMilliseconds = Math.Clamp(
                    WorldMaximumIntervalMilliseconds, WorldMinimumIntervalMilliseconds,
                    60_000);
                WorldSceneTimeoutMilliseconds = Math.Clamp(
                    WorldSceneTimeoutMilliseconds, 500, 30_000);
            }
        }
    }
}
