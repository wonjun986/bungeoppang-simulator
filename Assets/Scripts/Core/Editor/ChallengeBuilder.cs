using UnityEditor;
using UnityEngine;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>오늘의 도전: 하루 진행(Game)에 붙이고 평판·화면에 연결 (GameSceneBuilder가 마지막에 부름)</summary>
    internal static class ChallengeBuilder
    {
        public static DailyChallenge Build(ChallengeSettings settings, DayManager day, CustomerSpawner spawner, FlipCombo combo,
            ChangeMaker changeMaker, HomeShop shop, Reputation reputation, GameUI ui)
        {
            var challenge = day.gameObject.AddComponent<DailyChallenge>();
            var so = new SerializedObject(challenge);
            GameSceneBuilder.Prop(so, "settings").objectReferenceValue = settings;
            GameSceneBuilder.Prop(so, "dayManager").objectReferenceValue = day;
            GameSceneBuilder.Prop(so, "spawner").objectReferenceValue = spawner;
            GameSceneBuilder.Prop(so, "combo").objectReferenceValue = combo;
            GameSceneBuilder.Prop(so, "changeMaker").objectReferenceValue = changeMaker;
            GameSceneBuilder.Prop(so, "shop").objectReferenceValue = shop;
            so.ApplyModifiedPropertiesWithoutUndo();
            Link(reputation, challenge);
            Link(ui, challenge);
            return challenge;
        }

        private static void Link(Object to, DailyChallenge challenge)
        {
            var so = new SerializedObject(to);
            GameSceneBuilder.Prop(so, "challenge").objectReferenceValue = challenge;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
