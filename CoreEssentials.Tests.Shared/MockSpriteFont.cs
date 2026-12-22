using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CoreEssentials.Tests
{
    public static class MockSpriteFont
    {
        public static readonly SpriteFont Instance;

        static MockSpriteFont()
        {
            Instance = (SpriteFont)RuntimeHelpers.GetUninitializedObject(typeof(SpriteFont));

            var measureStringMethod = new Func<string, Vector2>(_ => new Vector2(10, 20));

            var field = typeof(SpriteFont).GetField("_measureStringMethod",
                BindingFlags.NonPublic | BindingFlags.Instance);

            if (field != null)
            {
                field.SetValue(Instance, measureStringMethod);
            }
        }
    }
}
