
// Gambit Vanguard core rules. Pure C#, no UnityEngine dependency,
// so the same file compiles in Unity and in the headless test harness.
// Developed by Aries Drake Hilton. Ported from Polyglot Procedural
// Engine v3.38.2 (src/gambit + src/tactics): chess where a capture
// drops both pieces into a 1v1 first-person duel; winner takes or
// holds the square and picks a perk that stays with the piece.
// Match ends when a king falls in a duel. No castling/en passant.
using System;
using System.Collections.Generic;

namespace GambitVanguard
{
    public enum PieceKind { Pawn, Knight, Bishop, Rook, Queen, King }
    public enum Phase { Board, Duel, Perk, Over }

    public sealed class WeaponDef
    {
        public string Name; public float Damage, FireRate, Spread, ProjectileSpeed, ReloadTime;
        public int ProjectileCount, AmmoMax; public string ColorHex;
        public WeaponDef Clone() { return (WeaponDef)MemberwiseClone(); }
    }

    public sealed class PerkDef
    {
        public string Id, Name, Description;
        public int HpBonus; public float FireRateMul = 1f, DamageMul = 1f, SpeedMul = 1f, MagMul = 1f, ReloadMul = 1f;
        public int Vampiric;
    }

    public sealed class Chapter
    {
        public int Level; public string Name, Subtitle, Description;
        public float EnemyHpMul, EnemyFireRateMul, EnemySpeedMul, AiAggression;
        public float EnemyDamageMul = 1f, EnemySpreadMul = 1f;
    }

    public sealed class Unit
    {
        public string Id; public PieceKind Kind; public int Side; // 0 White, 1 Black
        public int Row, Col; public bool Alive = true; public bool HasMoved;
        public int MaxHp, Hp; public List<string> Perks = new List<string>();
    }

    public struct Move
    {
        public string UnitId; public int Row, Col; public string CaptureId;
        public Move(string id, int r, int c, string cap) { UnitId = id; Row = r; Col = c; CaptureId = cap; }
    }

    public static class GambitData
    {
        public const float DuelSeconds = 45f;
        public static int MaxHp(PieceKind k)
        {
            switch (k) { case PieceKind.Pawn: return 100; case PieceKind.Queen: return 140;
                case PieceKind.King: return 160; default: return 120; }
        }
        public static float Value(PieceKind k)
        {
            switch (k) { case PieceKind.Pawn: return 1f; case PieceKind.Knight: return 3f;
                case PieceKind.Bishop: return 3.5f; case PieceKind.Rook: return 5f;
                case PieceKind.Queen: return 9f; default: return 100f; }
        }
        public static WeaponDef Weapon(PieceKind k)
        {
            switch (k)
            {
                case PieceKind.Pawn: return new WeaponDef { Name = "Pulse Carbine", Damage = 24, FireRate = 4.5f, Spread = 0.02f, ProjectileSpeed = 38, ProjectileCount = 1, AmmoMax = 20, ReloadTime = 1.2f, ColorHex = "#38bdf8" };
                case PieceKind.Knight: return new WeaponDef { Name = "Volt Scattergun", Damage = 15, FireRate = 1.6f, Spread = 0.08f, ProjectileSpeed = 32, ProjectileCount = 5, AmmoMax = 6, ReloadTime = 1.6f, ColorHex = "#a855f7" };
                case PieceKind.Bishop: return new WeaponDef { Name = "Chrono Beam Railgun", Damage = 68, FireRate = 1.0f, Spread = 0.005f, ProjectileSpeed = 55, ProjectileCount = 1, AmmoMax = 4, ReloadTime = 1.8f, ColorHex = "#eab308" };
                case PieceKind.Rook: return new WeaponDef { Name = "Heavy Fortress Mortar", Damage = 85, FireRate = 0.8f, Spread = 0.03f, ProjectileSpeed = 28, ProjectileCount = 1, AmmoMax = 3, ReloadTime = 2.0f, ColorHex = "#f97316" };
                case PieceKind.Queen: return new WeaponDef { Name = "Twin Plasma Repeater", Damage = 20, FireRate = 6.5f, Spread = 0.035f, ProjectileSpeed = 42, ProjectileCount = 2, AmmoMax = 30, ReloadTime = 1.4f, ColorHex = "#ec4899" };
                default: return new WeaponDef { Name = "Imperial Gilded Hand-Cannon", Damage = 75, FireRate = 1.4f, Spread = 0.015f, ProjectileSpeed = 45, ProjectileCount = 1, AmmoMax = 7, ReloadTime = 1.5f, ColorHex = "#facc15" };
            }
        }
        public static readonly PerkDef[] Perks =
        {
            new PerkDef { Id = "nanite_plating", Name = "Nanite Plating", Description = "+30 Max HP and restores all health.", HpBonus = 30 },
            new PerkDef { Id = "hyper_chamber", Name = "Hyper-Chamber", Description = "+25% weapon fire rate.", FireRateMul = 1.25f },
            new PerkDef { Id = "hollow_point", Name = "Hollow-Point Rounds", Description = "+25% projectile damage.", DamageMul = 1.25f },
            new PerkDef { Id = "kinetic_thrusters", Name = "Kinetic Thrusters", Description = "+20% arena movement speed.", SpeedMul = 1.2f },
            new PerkDef { Id = "vampiric_core", Name = "Vampiric Core", Description = "Restore +15 HP when your shot strikes.", Vampiric = 15 },
            new PerkDef { Id = "extended_mag", Name = "Extended Capacitor", Description = "+50% magazine, 30% faster reload.", MagMul = 1.5f, ReloadMul = 0.7f },
        };
        public static PerkDef PerkById(string id)
        { foreach (var p in Perks) if (p.Id == id) return p; return null; }
        public static readonly Chapter[] Campaign =
        {
            new Chapter { Level = 1, Name = "Chapter I: The Ivory Bastion", Subtitle = "Apprentice Skirmish", EnemyHpMul = 1f, EnemyFireRateMul = 1f, EnemySpeedMul = 1f, AiAggression = 1f, EnemyDamageMul = 0.62f, EnemySpreadMul = 2.8f, Description = "Standard battlefield skirmish against the apprentice order. Master your unit weapons and secure your first perks." },
            new Chapter { Level = 2, Name = "Chapter II: Crimson Citadel", Subtitle = "Fortified Veterans", EnemyHpMul = 1.3f, EnemyFireRateMul = 1.25f, EnemySpeedMul = 1.15f, AiAggression = 1.4f, EnemyDamageMul = 0.78f, EnemySpreadMul = 2.2f, Description = "Enemy pieces are reinforced with energized plating and heightened trigger response." },
            new Chapter { Level = 3, Name = "Chapter III: Void Grandmaster", Subtitle = "Final Royal Ascendancy", EnemyHpMul = 1.65f, EnemyFireRateMul = 1.5f, EnemySpeedMul = 1.3f, AiAggression = 1.8f, EnemyDamageMul = 0.95f, EnemySpreadMul = 1.7f, Description = "Face the supreme Obsidian Grandmaster. Elite marksmanship and an impenetrable King defensive phalanx." },
        };
    }

    public sealed class Match
    {
        public List<Unit> Units = new List<Unit>();
        public Phase Phase = Phase.Board;
        public Chapter Chapter; public int? Winner;
        public List<string> Log = new List<string>();
        public Move? Pending; public List<PerkDef> PerkChoices = new List<PerkDef>();
        public Unit PerkFor; private readonly Random rng;

        public Match(Chapter chapter = null, int seed = 20261219)
        {
            Chapter = chapter ?? GambitData.Campaign[0]; rng = new Random(seed);
            var back = new[] { PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop, PieceKind.Queen,
                               PieceKind.King, PieceKind.Bishop, PieceKind.Knight, PieceKind.Rook };
            for (int c = 0; c < 8; c++)
            {
                Add(PieceKind.Pawn, 0, 6, c); Add(back[c], 0, 7, c);
                Add(PieceKind.Pawn, 1, 1, c); Add(back[c], 1, 0, c);
            }
            Log.Add(Chapter.Name + ": " + Chapter.Subtitle + ". White to move.");
        }
        private void Add(PieceKind k, int side, int r, int c)
        {
            int hp = GambitData.MaxHp(k);
            if (side == 1) hp = (int)Math.Round(hp * Chapter.EnemyHpMul * 0.92f);
            Units.Add(new Unit { Id = (side == 0 ? "w_" : "b_") + k.ToString().ToLowerInvariant() + "_" + c,
                Kind = k, Side = side, Row = r, Col = c, MaxHp = hp, Hp = hp });
        }
        public Unit ById(string id) { foreach (var u in Units) if (u.Id == id) return u; return null; }
        public Unit At(int r, int c)
        { foreach (var u in Units) if (u.Alive && u.Row == r && u.Col == c) return u; return null; }

        public List<Move> LegalMoves(Unit u)
        {
            var outMoves = new List<Move>(); if (!u.Alive) return outMoves;
            void Try(int r, int c, bool captureOnly = false, bool moveOnly = false)
            {
                if (r < 0 || r > 7 || c < 0 || c > 7) return;
                var t = At(r, c);
                if (t == null) { if (!captureOnly) outMoves.Add(new Move(u.Id, r, c, null)); }
                else if (t.Side != u.Side && !moveOnly) outMoves.Add(new Move(u.Id, r, c, t.Id));
            }
            void Slide(int dr, int dc)
            {
                int r = u.Row + dr, c = u.Col + dc;
                while (r >= 0 && r < 8 && c >= 0 && c < 8)
                { var t = At(r, c); Try(r, c); if (t != null) break; r += dr; c += dc; }
            }
            switch (u.Kind)
            {
                case PieceKind.Pawn:
                    int fwd = u.Side == 0 ? -1 : 1;
                    if (At(u.Row + fwd, u.Col) == null)
                    {
                        Try(u.Row + fwd, u.Col, moveOnly: true);
                        int home = u.Side == 0 ? 6 : 1;
                        if (u.Row == home && At(u.Row + 2 * fwd, u.Col) == null)
                            Try(u.Row + 2 * fwd, u.Col, moveOnly: true);
                    }
                    Try(u.Row + fwd, u.Col - 1, captureOnly: true);
                    Try(u.Row + fwd, u.Col + 1, captureOnly: true);
                    break;
                case PieceKind.Knight:
                    foreach (var d in new[] { (-2,-1),(-2,1),(-1,-2),(-1,2),(1,-2),(1,2),(2,-1),(2,1) })
                        Try(u.Row + d.Item1, u.Col + d.Item2);
                    break;
                case PieceKind.Bishop:
                    Slide(-1,-1); Slide(-1,1); Slide(1,-1); Slide(1,1); break;
                case PieceKind.Rook:
                    Slide(-1,0); Slide(1,0); Slide(0,-1); Slide(0,1); break;
                case PieceKind.Queen:
                    Slide(-1,-1); Slide(-1,1); Slide(1,-1); Slide(1,1);
                    Slide(-1,0); Slide(1,0); Slide(0,-1); Slide(0,1); break;
                case PieceKind.King:
                    for (int dr = -1; dr <= 1; dr++) for (int dc = -1; dc <= 1; dc++)
                        if (dr != 0 || dc != 0) Try(u.Row + dr, u.Col + dc);
                    break;
            }
            return outMoves;
        }

        // Returns true when the move is a capture and a duel must be fought.
        public bool DeclareMove(Move m)
        {
            if (Phase != Phase.Board) throw new InvalidOperationException("not board phase");
            var u = ById(m.UnitId);
            if (m.CaptureId == null)
            {
                u.Row = m.Row; u.Col = m.Col; u.HasMoved = true; Promote(u);
                Log.Add(u.Kind + " moves."); return false;
            }
            Pending = m; Phase = Phase.Duel;
            var d = ById(m.CaptureId);
            Log.Add("Capture declared: " + u.Kind + " (" + GambitData.Weapon(u.Kind).Name + ") vs "
                    + d.Kind + " (" + GambitData.Weapon(d.Kind).Name + "). Duel.");
            return true;
        }

        public Unit ResolveDuel(bool attackerWins, bool timerExpired)
        {
            if (Phase != Phase.Duel || Pending == null) throw new InvalidOperationException("no duel");
            var atk = ById(Pending.Value.UnitId); var def = ById(Pending.Value.CaptureId);
            var victor = attackerWins ? atk : def; var loser = attackerWins ? def : atk;
            loser.Alive = false;
            if (attackerWins) { atk.Row = Pending.Value.Row; atk.Col = Pending.Value.Col; atk.HasMoved = true; }
            Promote(victor);
            Log.Add(timerExpired ? "Time expired. Defender " + def.Kind + " holds the square."
                : victor.Kind + " wins the duel and " + (attackerWins ? "takes" : "holds") + " the square.");
            Pending = null;
            if (!Units.Exists(x => x.Alive && x.Kind == PieceKind.King && x.Side == 0)) { Finish(1); return victor; }
            if (!Units.Exists(x => x.Alive && x.Kind == PieceKind.King && x.Side == 1)) { Finish(0); return victor; }
            PerkFor = victor; PerkChoices = DrawPerks(); Phase = Phase.Perk; return victor;
        }
        private List<PerkDef> DrawPerks()
        {
            var pool = new List<PerkDef>(GambitData.Perks); var outList = new List<PerkDef>();
            while (outList.Count < 3 && pool.Count > 0)
            { int i = rng.Next(pool.Count); outList.Add(pool[i]); pool.RemoveAt(i); }
            return outList;
        }
        public PerkDef PickPerk(string id)
        {
            if (Phase != Phase.Perk || PerkFor == null) throw new InvalidOperationException("no perk pick");
            var perk = PerkChoices.Find(p => p.Id == id);
            if (perk == null) throw new InvalidOperationException("perk not offered");
            PerkFor.Perks.Add(id); Log.Add(PerkFor.Kind + " gains " + perk.Name + ".");
            PerkFor = null; PerkChoices.Clear(); Phase = Phase.Board; return perk;
        }
        private void Promote(Unit u)
        { if (u.Kind == PieceKind.Pawn && (u.Row == 0 || u.Row == 7)) { u.Kind = PieceKind.Queen; Log.Add("Pawn promotes to Queen."); } }
        private void Finish(int w)
        { Winner = w; Phase = Phase.Over; Log.Add(w == 0 ? "The enemy King falls. Victory." : "Your King falls. Defeat."); }

        public Move? ChooseAiMove()
        {
            Move? best = null; float bestScore = float.NegativeInfinity;
            foreach (var u in Units)
            {
                if (!u.Alive || u.Side != 1) continue;
                foreach (var m in LegalMoves(u))
                {
                    float s = (float)rng.NextDouble();
                    if (m.CaptureId != null)
                    {
                        // Trade-aware: a capture starts a duel the attacker
                        // can lose, so price in the attacking piece too.
                        s += GambitData.Value(ById(m.CaptureId).Kind) * Chapter.AiAggression
                           - GambitData.Value(u.Kind) * 0.35f;
                        if (u.Kind == PieceKind.King) s -= 2f; // do not gamble the King cheaply
                    }
                    s += (7 - Math.Abs(3.5f - m.Col)) * 0.02f + m.Row * 0.03f;
                    if (s > bestScore) { bestScore = s; best = m; }
                }
            }
            return best;
        }
        // AI perk choice: survival first for royalty, damage otherwise.
        public PerkDef BestPerkChoice()
        {
            PerkDef best = null; float bestScore = float.NegativeInfinity;
            foreach (var p in PerkChoices)
            {
                float score = p.HpBonus * 0.08f + (p.DamageMul - 1f) * 8f
                    + (p.FireRateMul - 1f) * 6f + (p.SpeedMul - 1f) * 4f
                    + p.Vampiric * 0.12f + (p.MagMul - 1f) * 2f;
                if (PerkFor != null && PerkFor.Kind == PieceKind.King) score += p.HpBonus * 0.1f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }
        // Duel stats for a unit with perks and chapter scaling applied.
        public void DuelStats(Unit u, out WeaponDef weapon, out int hp, out float speed)
        {
            weapon = GambitData.Weapon(u.Kind); hp = u.MaxHp; speed = 5.2f;
            foreach (var id in u.Perks)
            {
                var p = GambitData.PerkById(id); if (p == null) continue;
                hp += p.HpBonus; weapon.FireRate *= p.FireRateMul; weapon.Damage *= p.DamageMul;
                speed *= p.SpeedMul; weapon.AmmoMax = (int)Math.Round(weapon.AmmoMax * p.MagMul);
                weapon.ReloadTime *= p.ReloadMul;
            }
            if (u.Side == 1) { weapon.FireRate *= Chapter.EnemyFireRateMul; weapon.Damage *= Chapter.EnemyDamageMul; weapon.Spread *= Chapter.EnemySpreadMul; speed *= Chapter.EnemySpeedMul; }
        }
    }
}
