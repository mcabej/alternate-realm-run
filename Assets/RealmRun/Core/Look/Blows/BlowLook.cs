namespace RealmRun
{
    /// <summary>What you see of one kind of blow, apart from him throwing it. d: metres down the hall to where you stand.</summary>
    abstract class BlowLook
    {
        /// <summary>He winds up in front of you. go: 0 until he lets go, and 1 as it lands.</summary>
        public abstract void Warn(Look look, Attack a, double d, double go);

        /// <summary>He threw it from down the hall. left: seconds until it lands.</summary>
        public abstract void Come(Look look, Attack a, double d, double left);

        /// <summary>You parried it. clean: just in time.</summary>
        public virtual void Meet(Look look, bool clean) => look.Ring(clean, 0);

        /// <summary>It has come down. leapt: he flew in with it.</summary>
        public virtual void Land(Look look, Run s, bool leapt) { }

        /// <summary>Seconds he stays in it after it has landed.</summary>
        public virtual double Stays => 0.2;
    }
}
