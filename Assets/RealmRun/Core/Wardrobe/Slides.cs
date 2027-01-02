using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>Everything about a body and a face that slides.</summary>
    public static class Slides
    {
        public static readonly Slide Frame = new Slide("Frame", "Frame", "Masculine", "Feminine"),
            Height = new Slide("Height", "Height", "Short", "Tall"),
            Build = new Slide("Build", "Build", "Slim", "Strong"),
            Shoulders = new Slide("Shoulders", "Shoulders", "Narrow", "Broad"),
            Chest = new Slide("Chest", "Chest", "Flat", "Full"),
            Waist = new Slide("Waist", "Waist", "Narrow", "Wide"),
            Hips = new Slide("Hips", "Hips", "Narrow", "Wide"),
            Legs = new Slide("Legs", "Legs", "Short", "Long"),
            Head = new Slide("Head", "Head", "Small", "Big");

        public static readonly Slide Jaw = new Slide("Jaw", "Jaw", "Narrow", "Square"),
            Chin = new Slide("Chin", "Chin", "Short", "Long"),
            Cheeks = new Slide("Cheeks", "Cheeks", "Hollow", "Round"),
            Nose = new Slide("Nose", "Nose", "Small", "Big"),
            Mouth = new Slide("Mouth", "Mouth", "Small", "Wide"),
            Lips = new Slide("Lips", "Mouth height", "Low", "High"),
            Mood = new Slide("Mood", "Mood", "Stern", "Smiling");

        public static readonly Slide EyeSize = new Slide("EyeSize", "Size", "Small", "Big"),
            EyeOpen = new Slide("EyeOpen", "Shape", "Narrow", "Open"),
            EyeTilt = new Slide("EyeTilt", "Tilt", "Gentle", "Sharp"),
            EyeApart = new Slide("EyeApart", "Distance", "Close", "Far"),
            BrowHeight = new Slide("BrowHeight", "Brow height", "Low", "High"),
            BrowTilt = new Slide("BrowTilt", "Brow tilt", "Gentle", "Fierce"),
            BrowThick = new Slide("BrowThick", "Brows", "Thin", "Thick");

        public static readonly IReadOnlyList<Slide> Body = new[] { Frame, Height, Build, Shoulders, Chest, Waist, Hips, Legs, Head },
            Face = new[] { Jaw, Chin, Cheeks, Nose, Mouth, Lips, Mood },
            Eyes = new[] { EyeSize, EyeOpen, EyeTilt, EyeApart, BrowHeight, BrowTilt, BrowThick },
            All = Body.Concat(Face).Concat(Eyes).ToArray();
    }
}
