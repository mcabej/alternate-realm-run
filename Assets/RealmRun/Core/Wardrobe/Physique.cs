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

        /// <summary>From 0 to 1.54: how much of the fuller chest an outfit can take is in it.</summary>
        public readonly double Bust;

        /// <summary>From 0 to 1: how far clothes are tailored to the feminine or masculine figure.</summary>
        public readonly double Feminine,
            Masculine;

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
            double legs = Of(Slides.Legs),
                feminine = Math.Max(0, frame),
                masculine = Math.Max(0, -frame);
            Tall = Her(0.955, 1.03) * (1 + 0.11 * Of(Slides.Height));
            Shoulders = Her(0.79, 1.11) * (1 + 0.16 * broad) * (1 + 0.05 * build);
            Hips = Her(1.07, 0.94) * (1 + 0.08 * hips);
            Torso = Her(0.955, 1.01) * (1 - 0.03 * legs);
            Legs = Her(1.055, 0.995) * (1 + 0.11 * legs);
            Arms = Her(0.94, 1.05) * (1 + 0.03 * legs) * (1 + 0.05 * Math.Max(0, build) + 0.09 * Math.Max(0, broad)); // both hands have to meet in front of a broad chest
            Bust = Math.Max(0, 0.85 * feminine + 0.55 * chest * (0.25 * Math.Max(0, 1 + frame) + 0.75 * feminine));
            Feminine = feminine;
            Masculine = masculine;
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
                        Her(0.84, 1.13) * (1 + 0.16 * build + 0.08 * broad),
                        Her(0.86, 1.02) * (1 + 0.16 * build + (frame > 0 ? 0.05 : 0.12) * chest)
                    );
                case "spine":
                    return new Girths(
                        Math.Max(0.52, Her(0.74, 0.97) * (1 + 0.17 * build + 0.22 * waist)),
                        Math.Max(0.54, Her(0.77, 0.97) * (1 + 0.17 * build + 0.19 * waist))
                    );
                case "hips":
                    return new Girths(
                        Her(1.06, 0.92) * (1 + 0.10 * build + 0.18 * hips + 0.04 * waist),
                        Her(1.07, 0.93) * (1 + 0.10 * build + 0.13 * hips + 0.04 * waist)
                    );
                case "clav":
                    double bulk = Her(0.84, 1.08) * (1 + 0.06 * build);
                    return new Girths(1, bulk, bulk);
                case "arm":
                    return new Girths(Her(0.74, 1.14) * (1 + 0.30 * build));
                case "fore":
                    return new Girths(Her(0.78, 1.10) * (1 + 0.25 * build));
                case "hand":
                    return new Girths(Her(0.80, 1.04) * (1 + 0.05 * build));
                case "thigh":
                    return new Girths(
                        Her(0.98, 1.02) * (1 + 0.22 * build + 0.12 * hips),
                        Her(1.01, 1.02) * (1 + 0.22 * build + 0.12 * hips)
                    );
                case "shin":
                    return new Girths(Her(0.85, 1.02) * (1 + 0.18 * build));
                case "foot":
                    return new Girths(Her(0.82, 1.03), Her(0.86, 1.03), Her(0.86, 1.03));
                case "neck":
                    double neck = Her(0.78, 1.12) * (1 + 0.18 * build);
                    return new Girths(neck, neck);
                case "head": // somebody tall has no bigger head for it, or hardly
                    return new Girths(Her(0.96, 1.01) * (1 + 0.11 * head) / Math.Sqrt(Tall));
                case "tail": // the skirts of a coat, which have to go round his hips and in front of his thighs
                    Girths round = Of("hips"),
                        thigh = Of("thigh");
                    return new Girths(
                        Math.Max(round.Across, Her(1.22, 0.95) * (1 + 0.07 * hips)),
                        Math.Max(Math.Max(round.Deep, thigh.Deep), Her(1.16, 0.96) * (1 + 0.05 * hips))
                    );
                default:
                    return new Girths(1);
            }
        }

        /// <summary>Whether these two have one body.</summary>
        public static bool Same(Looks a, Looks b) => Slides.Body.All(s => a[s] == b[s]);
    }
}
