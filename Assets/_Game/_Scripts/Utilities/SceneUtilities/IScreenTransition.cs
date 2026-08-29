using System;
using System.Collections;

namespace Utilities.SceneUtilities
{
    public interface IScreenTransition
    {
        void FadeIn(Action onComplete);
        void FadeOut(Action onComplete);
    }
}
