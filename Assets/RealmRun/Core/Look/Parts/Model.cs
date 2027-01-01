using System;

namespace RealmRun
{
    /// <summary>A mesh out of a file in Resources/Models/Parts, with a picture from Resources/Textures on it.</summary>
    public class Model : Part
    {
        public readonly string File,
            Picture;
        public readonly Finish Finish;

        /// <param name="name">What the mesh is called in its file.</param>
        public Model(string name, Finish finish, string picture = "Parts", string file = "Parts")
            : base(name)
        {
            File = file;
            Picture = picture;
            Finish = finish ?? throw new ArgumentNullException(nameof(finish));
        }
    }
}
