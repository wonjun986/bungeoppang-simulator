using UnityEngine;
using F = BungeoppangSim.Core.EditorTools.LowPolyFurniture;
using H = BungeoppangSim.Core.EditorTools.LowPolyHome;
using L = BungeoppangSim.Core.EditorTools.LowPolyModels;
using M = BungeoppangSim.Core.EditorTools.LowPolyRoom;
using N = BungeoppangSim.Core.EditorTools.LowPolyWindow;

namespace BungeoppangSim.Core.EditorTools
{
    /// <summary>
    /// 집 안 방 배치 (HomeBuilder가 부름). 방은 6 × 5 × 2.5, 현관 -Z / 창문 +Z, 바닥 가운데가 0.
    /// 가구 자리를 바꾸면 HomeSettings의 걷는 범위(room.areas)도 같이 고치기. 사서 놓는 가구는 HomeDecorBuilder
    /// </summary>
    internal static class RoomBuilder
    {
        private static Material Wood => L.Mat("Wood", L.Wood);
        private static Material Frame => L.Mat("HouseFrame", H.Frame);
        private static Material Brass => L.Mat("Coin", L.Coin, 0.55f);
        private static Material White => L.Mat("RoomMattress", H.Mattress);
        private static Material Dark => L.Mat("Dark", L.Dark, outline: 0f);
        private static Material Cream => L.Mat("RoomBlanketDot", H.BlanketDot, outline: 0f);

        public static GameObject Build(Transform root, Vector3 position, out ClickSpot bed)
        {
            Transform room = GameSceneBuilder.Empty("Room", root, position);
            Material wall = L.Mat("RoomWall", H.Wallpaper, outline: 0f);

            L.Part("Floor", room, L.Cube, L.Mat("RoomFloor", H.Floor, outline: 0f), new Vector3(0f, -0.05f, 0f), scale: new Vector3(6.2f, 0.1f, 5.2f));
            L.Part("FloorLines", room, M.FloorLines, L.Mat("RoomFloorLine", H.FloorLine, outline: 0f));
            L.Part("Ceiling", room, L.Cube, L.Mat("RoomCeiling", H.Ceiling, outline: 0f), new Vector3(0f, 2.55f, 0f), scale: new Vector3(6.4f, 0.1f, 5.4f));
            L.Part("WallWest", room, L.Cube, wall, new Vector3(-3.05f, 1.25f, 0f), scale: new Vector3(0.1f, 2.5f, 5.2f));
            L.Part("WallEast", room, L.Cube, wall, new Vector3(3.05f, 1.25f, 0f), scale: new Vector3(0.1f, 2.5f, 5.2f));
            L.Part("WallSouth", room, L.Cube, wall, new Vector3(0f, 1.25f, -2.55f), scale: new Vector3(6.2f, 2.5f, 0.1f));
            // 창문 벽: 창 구멍(가운데 x -0.7 / y 1.35, 1.7 × 1.1)을 비우고 네 조각
            const float wx = -0.7f, wy = 1.35f, ww = 1.7f, wh = 1.1f;
            WallPiece(room, wall, -3.1f, wx - ww * 0.5f, 0f, 2.5f);
            WallPiece(room, wall, wx + ww * 0.5f, 3.1f, 0f, 2.5f);
            WallPiece(room, wall, wx - ww * 0.5f, wx + ww * 0.5f, 0f, wy - wh * 0.5f);
            WallPiece(room, wall, wx - ww * 0.5f, wx + ww * 0.5f, wy + wh * 0.5f, 2.5f);
            // 걸레받이
            foreach (float z in new[] { -2.49f, 2.49f })
                L.Part("Baseboard", room, L.Cube, Wood, new Vector3(0f, 0.06f, z), scale: new Vector3(6f, 0.12f, 0.03f));
            foreach (float x in new[] { -2.99f, 2.99f })
                L.Part("Baseboard", room, L.Cube, Wood, new Vector3(x, 0.06f, 0f), scale: new Vector3(0.03f, 0.12f, 5f));

            BuildWindow(room, new Vector3(wx, wy, 2.5f));
            bed = BuildBed(room, new Vector3(1.75f, 0f, 1.15f));
            BuildTable(room, new Vector3(-0.65f, 0f, 0.65f));
            BuildDresser(room, new Vector3(-2.68f, 0f, 1.1f));
            BuildEntrance(room);
            BuildLamps(room);
            return room.gameObject;
        }

        private static void WallPiece(Transform room, Material mat, float x0, float x1, float y0, float y1) =>
            L.Part("WallNorth", room, L.Cube, mat, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 2.55f), scale: new Vector3(x1 - x0, y1 - y0, 0.1f));

        /// <summary>창틀·커튼 + 창밖 밤 풍경 (하늘판·별·건물 그림자·불빛·달)</summary>
        private static void BuildWindow(Transform room, Vector3 pos)
        {
            Transform t = GameSceneBuilder.Empty("Window", room, pos);
            L.Part("Frame", t, N.WindowFrame, Frame);
            L.Part("Latch", t, N.WindowLatch, Brass);
            foreach (float s in new[] { -1f, 1f })
            {
                Transform side = GameSceneBuilder.Empty(s < 0f ? "CurtainL" : "CurtainR", t, new Vector3(s * 1.04f, 0.72f, -0.1f));
                side.localScale = new Vector3(-s, 1f, 1f); // 오른쪽은 뒤집어서 바깥으로 묶이게
                L.Part("Cloth", side, N.CurtainMesh, L.Mat("RoomCurtain", H.Curtain));
                L.Part("Tie", side, N.CurtainTie, Cream);
            }
            L.Part("Rod", t, N.CurtainRod, Frame, new Vector3(0f, 0.75f, -0.135f));

            Transform view = GameSceneBuilder.Empty("NightView", t, new Vector3(0f, 0f, 1.6f));
            L.Part("Sky", view, L.Cube, L.Mat("RoomNightSky", H.NightSky, emissive: true, emission: 1f), new Vector3(0f, 0.5f, 0.6f), scale: new Vector3(9f, 6f, 0.05f));
            Material moon = L.Mat("RoomMoon", H.Moon, emissive: true, emission: 1f);
            L.Part("Stars", view, N.NightStars, moon, new Vector3(0f, 0.3f, 0.55f));
            L.Part("Skyline", view, N.NightSkyline, L.Mat("RoomSkyline", H.NightBuilding, outline: 0f), new Vector3(0f, -1.35f, 0f));
            L.Part("Lights", view, N.NightSkylineWindows, L.Mat("Window", L.Window, emissive: true), new Vector3(0f, -1.35f, 0f));
            L.Part("Moon", view, L.Sphere, moon, new Vector3(-0.72f, 0.38f, 0.45f), scale: new Vector3(0.36f, 0.36f, 0.05f));
        }

        /// <summary>바닥에 깐 이불 (누르면 자고 다음 날)</summary>
        private static ClickSpot BuildBed(Transform room, Vector3 pos)
        {
            Transform t = GameSceneBuilder.Empty("Bed", room, pos);
            L.Part("Mattress", t, M.MattressMesh, White);
            L.Part("Blanket", t, M.BlanketMesh, L.Mat("RoomBlanket", H.Blanket));
            L.Part("BlanketPetals", t, M.BlanketPetals, L.Mat("RoomBlanketPetal", H.BlanketPetal, outline: 0f));
            L.Part("BlanketDots", t, M.BlanketDots, Cream);
            L.Part("BlanketLeaves", t, M.BlanketLeaves, L.Mat("RoomBlanketLeaf", H.BlanketLeaf, outline: 0f));
            L.Part("BlanketFold", t, M.BlanketFold, White);
            Transform pillow = GameSceneBuilder.Empty("Pillow", t, new Vector3(0f, 0.215f, 0.79f));
            pillow.localEulerAngles = new Vector3(-6f, 0f, 0f);
            L.Part("Body", pillow, M.PillowMesh, L.Mat("RoomPillow", H.Pillow));
            L.Part("BandA", pillow, M.PillowBands(0), White);
            L.Part("BandB", pillow, M.PillowBands(1), L.Mat("RoomBlanket", H.Blanket));
            return HomeBuilder.AddSpot(t, "이불", "자고 내일 장사하기", new Vector3(0f, 0.18f, 0f), new Vector3(1.6f, 0.36f, 2.2f), new Vector3(-0.4f, 0.42f, 0.95f)); // 베개 옆 (가운데는 고양이 자리)
        }

        /// <summary>깔개와 밥상 + 팔고 남은 붕어빵·주전자·컵 + 방석</summary>
        private static void BuildTable(Transform room, Vector3 pos)
        {
            Transform rug = GameSceneBuilder.Empty("Rug", room, pos);
            Color[] braids = { H.Rug, H.RugLight, H.RugCream };
            for (int i = 0; i < braids.Length; i++)
                L.Part($"Braids{i}", rug, M.RugBraids(i), i == 0 ? L.Mat("RoomRug", H.Rug, outline: 0f) : L.Mat($"RoomRug{i}", braids[i], outline: 0f));
            L.Part("Fringe", rug, M.RugFringe, L.Mat("RoomRug2", H.RugCream, outline: 0f));

            Transform t = GameSceneBuilder.Empty("Table", room, pos);
            L.Part("Top", t, M.LowTable, Wood);
            L.Part("Inlay", t, M.TableInlay, Frame);
            Transform items = GameSceneBuilder.Empty("Items", t, new Vector3(0f, 0.34f, 0f));
            Transform plate = GameSceneBuilder.Empty("Plate", items, new Vector3(-0.12f, 0f, -0.12f));
            L.Part("Dish", plate, M.Plate, L.Mat("Ceramic", L.Ceramic, 0.45f));
            L.Part("Line", plate, M.PlateLine, L.Mat("BowlBlue", L.BowlBlue, 0.45f, outline: 0f));
            Bread(plate, new Vector3(-0.05f, 0.05f, 0f), new Vector3(0f, 25f, 0f));
            Bread(plate, new Vector3(0.05f, 0.075f, -0.01f), new Vector3(0f, -20f, 8f));

            Transform kettle = GameSceneBuilder.Empty("Kettle", items, new Vector3(0.22f, 0f, 0.18f));
            kettle.localEulerAngles = new Vector3(0f, 35f, 0f);
            L.Part("Body", kettle, M.KettleMesh, L.Mat("RoomKettle", H.Kettle, 0.5f));
            L.Part("Grip", kettle, M.KettleGrip, L.Mat("Dark", L.Dark, outline: 0f));
            Transform cup = GameSceneBuilder.Empty("Cup", items, new Vector3(0.24f, 0f, -0.16f));
            L.Part("Body", cup, M.Cup, L.Mat("BowlBlue", L.BowlBlue, 0.45f, outline: 0f));
            L.Part("Tea", cup, M.Tea, L.Mat("RoomTea", H.Tea, 0.45f, outline: 0f));

            Transform cushion = GameSceneBuilder.Empty("Cushion", room, pos + new Vector3(0f, M.RugTop + 0.05f, -0.85f));
            cushion.localEulerAngles = new Vector3(0f, 8f, 0f);
            L.Part("Body", cushion, M.Cushion, L.Mat("RoomPillow", H.Pillow));
            L.Part("Trim", cushion, M.CushionTrim, Cream);
        }

        // 접시에 놓인 붕어빵 (비늘·눈까지)
        private static void Bread(Transform plate, Vector3 at, Vector3 euler)
        {
            Transform t = GameSceneBuilder.Empty("Bungeoppang", plate, at);
            t.localEulerAngles = euler;
            t.localScale = Vector3.one * 0.36f;
            L.Part("Fish", t, L.Fish, L.Mat("Bungeoppang", L.Baked, 0.2f));
            L.Part("Crust", t, L.FishCrust, L.Mat("BungeoppangCrust", L.Baked * 0.75f, 0.2f, outline: 0f));
            L.Part("Eyes", t, L.FishEyes, Dark);
        }

        /// <summary>서랍장 + 위에 액자·화분 (가운데는 어항 자리)</summary>
        private static void BuildDresser(Transform room, Vector3 pos)
        {
            Transform t = GameSceneBuilder.Empty("Dresser", room, pos);
            t.localEulerAngles = new Vector3(0f, -90f, 0f); // 앞(-Z)이 방 안쪽(+X). 여기서는 +X가 창문 쪽(+Z)
            L.Part("Body", t, F.Dresser, Frame);
            L.Part("Fronts", t, F.DresserFronts, Wood);
            L.Part("Knobs", t, F.DresserKnobs, Brass);

            Transform photo = GameSceneBuilder.Empty("Photo", t, new Vector3(-0.49f, 1.045f, 0.04f));
            photo.localEulerAngles = new Vector3(12f, -16f, 0f); // 살짝 눕고 방 가운데 쪽을 봄
            L.Part("Frame", photo, F.PhotoFrame, Wood);
            L.Part("Sky", photo, F.PhotoSky, L.Mat("RoomPhotoSky", H.PhotoSky, outline: 0f));
            L.Part("Roof", photo, F.PhotoRoof, L.Mat("GiftDrawRoof", new Color(0.88f, 0.28f, 0.22f), outline: 0f));
            L.Part("Stall", photo, F.PhotoStall, L.Mat("GiftDrawStall", new Color(0.66f, 0.44f, 0.27f), outline: 0f));
            L.Part("Faces", photo, F.PhotoFaces, L.Mat("GiftDrawFace", new Color(1f, 0.82f, 0.66f), outline: 0f));
            L.Part("Lines", photo, F.PhotoLines, Dark);

            Transform plant = GameSceneBuilder.Empty("Plant", t, new Vector3(0.48f, 0.875f, 0f));
            plant.localScale = Vector3.one * 0.7f;
            L.Part("Pot", plant, H.PlantPot, L.Mat("HousePot", H.Pot));
            L.Part("Soil", plant, H.PlantSoil, L.Mat("PlantSoil", H.Soil, outline: 0f));
            L.Part("Leaves", plant, F.PlantBroadLeaves, L.Mat("RoomLeaf", H.RoomLeaf));
        }

        /// <summary>현관: 안쪽 문 + 깔개와 슬리퍼 + 신발 + 옷걸이</summary>
        private static void BuildEntrance(Transform room)
        {
            Transform t = GameSceneBuilder.Empty("Entrance", room, new Vector3(0f, 0f, -2.5f));
            t.localEulerAngles = new Vector3(0f, 180f, 0f); // 앞(-Z)이 방 안쪽
            L.Part("Frame", t, H.DoorFrame, Frame, new Vector3(0f, 0f, -0.04f), new Vector3(0f, 90f, 0f));
            L.Part("Panel", t, F.DoorPanel, L.Mat("HouseDoor", H.DoorWood), new Vector3(0f, 0f, -0.03f));
            L.Part("Handle", t, F.DoorHandle, Brass, new Vector3(0f, 0f, -0.03f));

            Transform mat = GameSceneBuilder.Empty("Mat", room, new Vector3(0f, 0f, -2.15f));
            L.Part("Cloth", mat, F.DoorMat(false), L.Mat("RoomRug", H.Rug, outline: 0f));
            L.Part("Border", mat, F.DoorMat(true), L.Mat("RoomRug2", H.RugCream, outline: 0f));
            L.Part("SlipperSoles", mat, F.SlipperSoles, Cream, new Vector3(-0.32f, 0.018f, 0.02f), new Vector3(0f, 180f, 0f));
            L.Part("SlipperTops", mat, F.SlipperTops, L.Mat("Tarp", L.Tarp), new Vector3(-0.32f, 0.018f, 0.02f), new Vector3(0f, 180f, 0f));
            L.Part("Shoes", room, LowPolyLegs.ShoePair, L.Mat("Door", L.Door), new Vector3(0.75f, 1f, -2.25f));

            Transform rack = GameSceneBuilder.Empty("Rack", room, new Vector3(1.9f, 1.75f, -2.5f));
            rack.localEulerAngles = new Vector3(0f, 180f, 0f);
            L.Part("Bar", rack, F.HookBar, Wood);
            var scarfPeg = new Vector3(F.Pegs[3], 0f, 0f);
            L.Part("Scarf", rack, F.HangingScarf, L.Mat("Scarf", L.Scarf), scarfPeg);
            L.Part("ScarfStripes", rack, F.HangingScarfStripes, L.Mat("Tarp", L.Tarp), scarfPeg);
            var apronPeg = new Vector3(F.Pegs[1], 0f, 0f);
            L.Part("Apron", rack, F.HangingApron, L.Mat("Tarp", L.Tarp), apronPeg);
            L.Part("ApronTrim", rack, F.ApronTrim, L.Mat("TarpLight", L.TarpLight), apronPeg);
        }

        /// <summary>스탠드 (이불 머리맡) + 천장등</summary>
        private static void BuildLamps(Transform room)
        {
            Transform lamp = GameSceneBuilder.Empty("Lamp", room, new Vector3(2.7f, 0f, 2.2f));
            L.Part("Stand", lamp, F.LampStand, Frame);
            L.Part("Shade", lamp, F.LampShade, L.Mat("RoomLampShade", new Color(1f, 0.8f, 0.5f), emissive: true, emission: 1.1f));
            HomeBuilder.SetUpLight(GameSceneBuilder.PointLight("Light", lamp, new Vector3(-0.75f, 1.2f, -0.75f)), new Color(1f, 0.72f, 0.42f), 1.3f, 5f);

            L.Part("CeilingLamp", room, L.Cube, L.Mat("RoomCeilingLamp", new Color(1f, 0.93f, 0.78f), emissive: true, emission: 1f),
                new Vector3(0f, 2.46f, 0f), scale: new Vector3(0.88f, 0.07f, 0.88f));
            L.Part("CeilingLampFrame", room, F.CeilingLampFrame, Wood, new Vector3(0f, 2.5f, 0f));
            HomeBuilder.SetUpLight(GameSceneBuilder.PointLight("CeilingLight", room, new Vector3(0f, 1.7f, 0f)), new Color(1f, 0.88f, 0.7f), 2.2f, 7f);
        }
    }
}
