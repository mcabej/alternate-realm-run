namespace RealmRun
{
    /// <summary>How much of everything one hit gets.</summary>
    sealed class Weight
    {
        public double Freeze, // seconds everything holds still, if the rules do not have it longer. Only for a hit no blow can follow at once: a thumb that goes on tapping meanwhile would pay for it
            Slow, // seconds of slow motion after that, and how fast time goes in it
            Pace = 1;
        public double Kick, // metres the camera is knocked aside, how far it rolls, how many degrees it goes in, and seconds it shakes
            Roll,
            Zoom,
            Shake;
        public int Sparks,
            Shards;
        public double Fast = 8, // metres a second they fly
            Wide = 0.5; // 0: all of them the way the blade went. 1: everywhere
        public double Line; // metres of light along the cut
        public double Light,
            Reach = 6; // and how far that gets, in metres
        public int Color = 0xffffff, // of the light, and of what breaks off
            Chips = Palette.Man;
    }
}
