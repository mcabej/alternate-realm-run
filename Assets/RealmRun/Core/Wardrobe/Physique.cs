using System;
using System.Linq;

namespace RealmRun
{
    /// <summary>
    /// What somebody's slides make of the one body everything in the wardrobe was made for: how long and how wide its skeleton gets, and how
    /// thick what hangs on it. 1 is as it was made.
    /// </summary>
    public sealed class Physique
    {
        readonly double frame,
            build,
            broad,
            hips,
            waist,
            chest,
            head;

        /// <summary>The whole of him, and then his parts next to that.</summary>
        public readonly double Tall,
            Torso,
            Legs,
            Arms,
            Shoulders,
            Hips;

        /// <summary>From 0 to 1.3: how much of the fuller chest an outfit can take is in it.</summary>
        public readonly double Bust;

        public Physique(Looks looks)
        {
            double Of(Slide s) => looks[s] / (double)Slide.Most;
            frame = Of(Slides.Frame);
            build = Of(Slides.Build);
            broad = Of(Slides.Shoulders);
            hips = Of(Slides.Hips);
            waist = Of(Slides.Waist);
            chest = Of(Slides.Chest);
            head = Of(Slides.Head);
            double legs = Of(Slides.Legs);
            Tall = Her(0.945, 1.015) * (1 + 0.11 * Of(Slides.Height));
            Shoulders = Her(0.84, 1.04) * (1 + 0.16 * broad) * (1 + 0.05 * build);
            Hips = Her(1.02, 1) * (1 + 0.08 * hips);
            Torso = Her(0.97, 1) * (1 - 0.03 * legs);
            Legs = Her(1.03, 1) * (1 + 0.11 * legs);
            Arms = Her(0.94, 1) * (1 + 0.03 * legs) * (1 + 0.05 * Math.Max(0, build) + 0.09 * Math.Max(0, broad)); // both hands have to meet in front of a broad chest
            Bust = Math.Max(0, 0.7 * Math.Max(0, frame) + 0.6 * chest * (0.35 + 0.65 * Math.Max(0, frame)));
        }

        // he: at the masculine end, her: at the feminine one
        double Her(double her, double he) => frame > 0 ? 1 + (her - 1) * frame : 1 - (he - 1) * frame;

        /// <summary>bone: as it is called in the skeleton, without its side.</summary>
        public Girths Of(string bone)
        {
            switch (bone)
            {
                case "chest":
                    return new Girths(
                        Her(0.88, 1.03) * (1 + 0.16 * build + 0.08 * broad),
                        Her(0.90, 1.02) * (1 + 0.16 * build + 0.05 * chest)
                    );
                case "spine":
                    return new Girths(
                        Her(0.78, 1.02) * (1 + 0.17 * build + 0.24 * waist),
                        Her(0.82, 1) * (1 + 0.17 * build + 0.20 * waist)
                    );
                case "hips":
                    return new Girths(
                        Her(0.93, 1) * (1 + 0.10 * build + 0.18 * hips + 0.04 * waist),
                        Her(0.92, 1) * (1 + 0.10 * build + 0.13 * hips + 0.04 * waist)
                    );
                case "clav":
                    double bulk = Her(0.9, 1.02) * (1 + 0.06 * build);
                    return new Girths(1, bulk, bulk);
                case "arm":
                    return new Girths(Her(0.80, 1.03) * (1 + 0.33 * build));
                case "fore":
                    return new Girths(Her(0.84, 1.02) * (1 + 0.27 * build));
                case "hand":
                    return new Girths(Her(0.86, 1) * (1 + 0.05 * build));
                case "thigh":
                    return new Girths(Her(0.84, 1) * (1 + 0.24 * build + 0.12 * hips));
                case "shin":
                    return new Girths(Her(0.9, 1) * (1 + 0.19 * build));
                case "foot":
                    return new Girths(Her(0.88, 1), Her(0.92, 1), Her(0.92, 1));
                case "neck":
                    double neck = Her(0.84, 1.04) * (1 + 0.18 * build);
                    return new Girths(neck, neck);
                case "head": // somebody tall has no bigger head for it, or hardly
                    return new Girths((1 + 0.11 * head) / Math.Sqrt(Tall));
                case "tail": // the skirts of a coat, which have to go round his hips and in front of his thighs
                    Girths round = Of("hips"),
                        thigh = Of("thigh");
                    return new Girths(
                        Math.Max(round.Across, Her(1.18, 1) * (1 + 0.07 * hips)),
                        Math.Max(Math.Max(round.Deep, thigh.Deep), Her(1.12, 1) * (1 + 0.05 * hips))
                    );
                default:
                    return new Girths(1);
            }
        }

        /// <summary>Whether these two have one body.</summary>
        public static bool Same(Looks a, Looks b) => Slides.Body.All(s => a[s] == b[s]);
    }
}
