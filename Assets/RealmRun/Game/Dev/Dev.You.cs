#if UNITY_EDITOR || REALMRUN_STAGING
using UnityEngine;

namespace RealmRun
{
    // You cannot die, and how many lives you have
    sealed partial class Dev
    {
        void YouPart()
        {
            Head("You");
            Switch("Can’t die", "You still get hit, but the last life stays", () => undying, on => undying = on);
            Number(
                "Lives",
                () => lives == 0 ? "As usual" : lives.ToString(),
                by =>
                {
                    lives = Mathf.Clamp(lives + by, 0, MostLives);
                    SetHunter();
                }
            );
        }
    }
}
#endif
