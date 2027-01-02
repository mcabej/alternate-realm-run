using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Takes the pictures on the tiles of the mirror: one of everything in the wardrobe, on somebody who has nothing else to look at, and one of
    /// everybody you can start from. Take them again when a piece changes.
    /// </summary>
    static class Tiles
    {
        const string Folder = "Wardrobe/";
        const int Wide = 192,
            High = 240;

        // Where the camera is. turn: degrees round him, 0 is from the front. up: from the middle of his head, or from the floor when all of him is on it. tall: metres from its bottom to its top
        readonly struct Shot
        {
            public readonly float Turn,
                Up,
                Tall;
            public readonly bool Whole;

            public Shot(float turn, float up, float tall, bool whole = false)
            {
                Turn = turn;
                Up = up;
                Tall = tall;
                Whole = whole;
            }
        }

        [MenuItem("Realm Run/Take the pictures of the wardrobe again")]
        public static void TakeAll()
        {
            Directory.CreateDirectory(Pictures.Folder + Folder);
            foreach (var start in Starts.All)
                Take("Start " + start.Name, start.Looks, new Shot(-24, -0.06f, 0.56f));
            foreach (var slot in Wardrobe.Slots)
            foreach (var choice in slot.Choices.Where(c => !c.None))
            {
                var looks = Dressed(slot, choice);
                looks[slot] = choice;
                Take(choice.Id, looks, Of(slot, choice));
            }
            AssetDatabase.Refresh();
        }

        static Shot Of(Slot slot, Choice choice) =>
            slot == Wardrobe.Face ? new Shot(-20, -0.03f, 0.36f)
            : slot == Wardrobe.Eyes ? new Shot(0, -0.045f, 0.17f)
            : slot == Wardrobe.Ears ? new Shot(-62, -0.03f, 0.26f)
            : slot == Wardrobe.Fringe ? new Shot(-16, 0.01f, 0.38f)
            : slot == Wardrobe.Back
                ? choice.Id == "BackLong" || choice.Id == "BackTail" || choice.Id == "BackTwin" ? new Shot(-150, -0.14f, 0.74f)
                    : new Shot(-150, 0, 0.42f)
            : slot == Wardrobe.Beard ? new Shot(-24, -0.08f, 0.25f)
            : slot == Wardrobe.Mark ? new Shot(-14, -0.04f, 0.27f)
            : slot == Wardrobe.Top ? new Shot(-24, 0.05f, 0.48f)
            : slot == Wardrobe.Over ? new Shot(-145, 0.86f, 1.9f, true)
            : new Shot(-20, 0.86f, 1.9f, true);

        // Hair in a light colour shows best on the dark tiles. What is worn is seen in the colours of whoever starts with it
        static Looks Dressed(Slot slot, Choice choice)
        {
            bool worn = slot == Wardrobe.Outfit || slot == Wardrobe.Over;
            var looks = (worn ? Starts.All.First(s => s.Looks[slot] == choice) : Starts.Hunter).Looks.Copy();
            if (slot == Wardrobe.Outfit)
                looks[Wardrobe.Over] = Wardrobe.Over.Find("");
            if (worn)
                return looks;
            looks[Wardrobe.Face] = Wardrobe.Face.Find("Soft");
            looks[Wardrobe.Fringe] = Wardrobe.Fringe.Find("");
            looks[Wardrobe.Back] = Wardrobe.Back.Find("BackCrop");
            if (slot == Wardrobe.Top) // what goes on a head has room for hair under it
            {
                looks[Wardrobe.Fringe] = Wardrobe.Fringe.Find("FringeSwept");
                looks[Wardrobe.Back] = Wardrobe.Back.Find("BackShort");
            }
            looks[Slides.Mood] = 0;
            looks[Dyes.Skin] = 0xe3bb9c;
            looks[Dyes.Hair] = looks[Dyes.Brows] = 0xb9c0cc;
            looks[Dyes.Tips] = 0xf2f4fb;
            looks[Dyes.Mark] = 0x3aa0ff;
            looks[Dyes.Over] = 0x6e1620;
            return looks;
        }

        static void Take(string name, Looks looks, Shot shot)
        {
            using var suit = new Suit(looks, rack, null);
            var body = UnityEngine.Object.Instantiate(suit.Model);
            body.SetActive(true);
            var cloth = Array.ConvertAll(suit.Pictures, Materials.Studio);
            body.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials = cloth;
            var turn = suit.Toward(shot.Turn);
            body.transform.rotation = turn;
            var at = shot.Whole ? Vector3.up * shot.Up * suit.Head.y / 1.53f : turn * suit.Head + Vector3.up * shot.Up;
            Pictures.Take(body, Folder + name, Wide, High, at + Vector3.back * 5, Quaternion.identity, shot.Tall / 2);
            Array.ForEach(cloth, Scrap.Throw);
        }

        static readonly Rack rack = new Rack();
    }
}
