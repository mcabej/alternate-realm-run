using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>How it stands this frame between you and one foe, as the rules have it.</summary>
    readonly struct Bout
    {
        /// <summary>Nothing while he still waits down the hall.</summary>
        public readonly Fight Fight;
        public readonly Foe Foe;

        /// <summary>His own attack, if one is under way.</summary>
        public readonly Attack Attack;

        /// <summary>You broke his guard, and your combo is on.</summary>
        public readonly bool Broken;

        /// <summary>You can hit him, without a combo.</summary>
        public readonly bool Open;

        /// <summary>It is he who stands in front of you.</summary>
        public readonly bool Front;

        /// <summary>The next blow he still has to throw, which is what his arms are busy with.</summary>
        public readonly Coming Next;

        /// <summary>The blow to warn you of, which is what the marks and the colours show.</summary>
        public readonly Coming Warning;

        /// <summary>How far he has wound up for the one you are warned of, from 0 to 1.</summary>
        public readonly double Winds;

        /// <summary>lead: seconds from when a blow is on its way until it lands.</summary>
        public Bout(Fight fight, Foe foe, double lead)
        {
            Fight = fight;
            Foe = foe;
            Attack = fight?.Attack != null && fight.Attack.Foe == foe ? fight.Attack : null;
            Broken = fight?.Combo != null && fight.Combo.Foe == foe;
            Open = !Broken && foe.Open > 0;
            Front = fight == null || fight.Front == foe;
            Next = NextOf(Attack, foe, lead);
            Warning = WarningOf(Attack, foe, lead);
            Winds = Warning.Blow != null ? Clamp(Attack.Time / Math.Max(0.1, (Warning.Blow.After - lead) * 0.75), 0, 1) : 0;
        }

        /// <summary>It is not his turn, and he does nothing.</summary>
        public bool Idle => Fight != null && !Front && Attack == null && Foe.Open == 0;

        /// <summary>Somebody else is the one to watch now, even if it is he who stands in front.</summary>
        public bool Aside => Fight != null && !Broken && Foe.Open == 0 && Foe != (Fight.Attack?.Foe ?? Fight.Combo?.Foe ?? Fight.Front);

        /// <summary>He attacks, and it is not he who stands in front of you.</summary>
        public bool Beside => Attack != null && !Front && !Broken;

        /// <summary>He comes at you from the side with a blow you have to parry.</summary>
        public bool CutsIn => Beside && !Dark && !Attack.Parried;

        /// <summary>You are warned of a blow you cannot parry.</summary>
        public bool Dark => Warning.Blow != null && !Warning.Blow.Kind.CanParry;

        /// <summary>He has a guard, and it takes your hit for him.</summary>
        public bool Guards => !Open && !Broken && Foe.MaxGuard > 0 && !(Fight != null && Fight.CanPress(Foe));

        // One you parried is over, and a wave has left his hands well before it reaches you
        static Coming NextOf(Attack a, Foe e, double lead)
        {
            var last = new Coming(null, 9, 0, lead);
            if (a == null)
                return last;
            double t = a.Left;
            for (int j = a.Index; j < a.Blows.Count; j++)
            {
                var b = a.Blows[j];
                if (j > a.Index)
                    t += b.After;
                if (b.Foe != e)
                    break;
                if (j == a.Index && a.Parried)
                    continue;
                last = new Coming(b, b.IsWave ? t - WaveTime : t, j, lead);
                if (last.Left > -LateBy)
                    return last;
            }
            return last;
        }

        // Once a wave has left his hands it is the one after that, if that is his as well
        static Coming WarningOf(Attack a, Foe e, double lead)
        {
            if (a == null)
                return new Coming(null, 9, 0, lead);
            int j = a.Index;
            var warn = a.Now;
            double left = a.Left;
            if (warn.Far)
            {
                while (j < a.Blows.Count - 1 && a.Blows[j + 1].Foe == e && warn.IsWave && left < WaveTime - 0.12)
                {
                    warn = a.Blows[++j];
                    left += warn.After;
                }
                if (warn.IsWave)
                    left -= WaveTime;
            }
            return new Coming(warn, left, j, lead);
        }
    }
}
