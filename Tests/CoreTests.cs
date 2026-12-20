
using System;
using GambitVanguard;
public static class Program
{
    static int passed=0, failed=0;
    static void Check(string name,bool ok){ if(ok){passed++;Console.WriteLine("PASS "+name);} else {failed++;Console.WriteLine("FAIL "+name);} }
    public static int Main()
    {
        var m=new Match();
        Check("32 units", m.Units.Count==32);
        Check("white pawn double step", m.LegalMoves(m.At(6,4)).Count==2);
        Check("knight 2 moves", m.LegalMoves(m.At(7,1)).Count==2);
        Check("bishop blocked", m.LegalMoves(m.At(7,2)).Count==0);
        // e2-e4, d7-d5, exd5 capture duel
        Move Find(Match mm,int r,int c,int tr,int tc){ foreach(var mv in mm.LegalMoves(mm.At(r,c))) if(mv.Row==tr&&mv.Col==tc) return mv; throw new Exception("no move"); }
        Check("e4 quiet", !m.DeclareMove(Find(m,6,4,4,4)));
        Check("d5 quiet", !m.DeclareMove(Find(m,1,3,3,3)));
        Check("exd5 capture duel", m.DeclareMove(Find(m,4,4,3,3)) && m.Phase==Phase.Duel);
        var victor=m.ResolveDuel(true,false);
        Check("attacker takes square", victor.Row==3&&victor.Col==3&&m.Phase==Phase.Perk);
        Check("3 perk choices", m.PerkChoices.Count==3);
        m.PickPerk(m.PerkChoices[0].Id);
        Check("perk stored, board phase", victor.Perks.Count==1&&m.Phase==Phase.Board);
        var ai=m.ChooseAiMove(); Check("ai move exists", ai!=null);
        // weapons/perks/campaign data parity with Polyglot v3.38.2
        Check("pawn weapon", GambitData.Weapon(PieceKind.Pawn).Name=="Pulse Carbine"&&GambitData.Weapon(PieceKind.Pawn).Damage==24);
        Check("queen weapon", GambitData.Weapon(PieceKind.Queen).ProjectileCount==2);
        Check("6 perks", GambitData.Perks.Length==6);
        Check("3 chapters", GambitData.Campaign.Length==3&&GambitData.Campaign[2].EnemyHpMul==1.65f);
        Check("45s duel", GambitData.DuelSeconds==45f);
        // timer: defender holds
        var m2=new Match(); m2.DeclareMove(Find(m2,6,4,4,4)); m2.DeclareMove(Find(m2,1,3,3,3));
        m2.DeclareMove(Find(m2,4,4,3,3)); var v2=m2.ResolveDuel(false,true);
        Check("timer defender holds", v2.Side==1&&v2.Row==3&&v2.Col==3);
        // promotion
        var m3=new Match(); var pawn=m3.At(6,0); m3.At(1,0).Alive=false; m3.At(0,0).Alive=false; pawn.Row=1;
        Move pm=default(Move); foreach(var mv in m3.LegalMoves(pawn)) if(mv.Row==0&&mv.Col==0) pm=mv; m3.DeclareMove(pm); Check("promotion to queen", pawn.Kind==PieceKind.Queen);
        // v0.3 balance: enemy damage/spread scaling, best perk
        var m4=new Match(); WeaponDef ew; int ehp; float esp;
        m4.DuelStats(m4.At(1,4), out ew, out ehp, out esp);
        Check("chapter1 enemy pawn damage scaled", ew.Damage < 24f && ew.Damage > 12f);
        Check("chapter1 enemy spread widened", ew.Spread > GambitData.Weapon(PieceKind.Pawn).Spread);
        WeaponDef pw; int php; float psp; m4.DuelStats(m4.At(6,4), out pw, out php, out psp);
        Check("player pawn damage unscaled", pw.Damage==24f);
        var m5=new Match(GambitData.Campaign[2]); WeaponDef ew3; int ehp3; float esp3;
        m5.DuelStats(m5.At(1,4), out ew3, out ehp3, out esp3);
        Check("chapter3 enemy near full damage", ew3.Damage > ew.Damage);
        Console.WriteLine(passed+" passed, "+failed+" failed");
        return failed==0?0:1;
    }
}
