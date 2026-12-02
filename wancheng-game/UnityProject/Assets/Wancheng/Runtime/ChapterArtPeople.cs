using UnityEngine;

namespace Wancheng
{
    internal sealed partial class ChapterArtBuilder
    {
        private Transform Soldier(Transform parent, string name, Vector3 position, float turn, Material clothing, float height,
                                  int identity, bool shield = false, bool defender = false)
        {
            var person = Person(parent, name, position, turn, clothing, height, identity, true, defender);
            if (shield)
            {
                var shieldRoot = DressShield(person, "吴成 · 木盾", new Vector3(0.38f, 0.76f, -0.04f));
                shieldRoot.localRotation = Quaternion.Euler(6f, -19f, 11f);
            }
            if (name == "吴成")
                ArmyWeapon("SheathedSword", "吴成 · 束在腰侧的带鞘刀", person,
                    new Vector3(-.235f, .96f, -.027f), Quaternion.Euler(7f, 0f, 154f));
            if (identity == 2 && !GiveSpear(person))
            {
                Rod(person, "带队兵 · 长柄", new Vector3(-.41f,.03f,.09f), new Vector3(-.55f,2.03f,.04f), .035f, timber);
                var tip = Oval(person, "带队兵 · 尖头", new Vector3(-.56f,2.09f,.04f),
                               new Vector3(.059f, .18f, .026f), iron);
                tip.localRotation = Quaternion.Euler(2f, 0f, -4f);
            }
            return person;
        }

        private Transform Person(Transform parent, string name, Vector3 position, float turn, Material clothing, float height,
                                 int identity, bool armor, bool defender = false)
        {
            var actor = Group(parent, name, position);
            actor.localRotation = Quaternion.Euler(0, turn, 0);
            actor.localScale = Vector3.one * height;
            var textile = Surface("#a79a83", clothGrain, 0.13f);
            var sash = Cloth(identity == 2 ? "#6a4b3d" : identity == 6 ? "#7e5539" : "#504e40");
            var trousers = Cloth(identity == 4 || identity == 6 ? "#635249" : "#3d4444");
            var boots = Surface("#50443a", woodGrain, 0.18f);
            var skin = Surface(identity == 1 || identity == 6 ? "#bf9478" : "#a98164", paperGrain, 0.24f);
            var hair = Surface("#303037", null, 0.18f);
            var leather = Surface("#5b4b40", woodGrain, 0.17f);
            var alternate = Surface("#796453", woodGrain, 0.18f);

            var legs = armor ? new Transform[2] : null;
            for (int index = 0; index < 2; index++)
            {
                int side = index * 2 - 1;
                float x = side * (identity == 1 ? 0.105f : .12f);
                Vector3 hip = armor ? new Vector3(side * .095f, .674f, .012f) : Vector3.zero;
                Vector3 knee = armor ? new Vector3(hip.x, .365f, .016f) : Vector3.zero;
                Transform thigh = armor ? Group(actor, "大腿", hip) : actor;
                Oval(thigh, "裤腿", new Vector3(x,.52f,.031f) - hip, new Vector3(.225f,.51f,.219f), trousers);
                Transform shin = armor ? Group(thigh, "小腿", knee - hip) : actor;
                if (armor)
                    legs[index] = thigh;

                Oval(shin, "鞋头", new Vector3(x,.077f,-.083f) - knee, new Vector3(.18f,.147f,.34f), boots);
                Rod(shin, "布裹行縢", new Vector3(x,.13f,.022f) - knee, new Vector3(x * .99f,.38f,.035f) - knee, .152f, trousers);
                for (int wrap = 0; wrap < 4; wrap++)
                {
                    float y = .145f + wrap * .051f;
                    var band = Rod(shin, "交叠的行縢", new Vector3(x,y,.026f) - knee, new Vector3(x+side*.01f,y+.012f,.031f) - knee, .161f, sash);
                    band.localRotation = Quaternion.Euler(2,0,10f * (wrap % 2 == 0 ? 1 : -1));
                }
            }

            var torso = Group(actor, "布衣与甲", new Vector3(0,.86f,0));
            Lathe(torso, "布衣下摆", Vector3.zero, new[] {-.355f,-.20f,-.07f,.025f},
                  new[] {new Vector2(.249f,.147f),new Vector2(.248f,.165f),new Vector2(.23f,.154f),new Vector2(.20f,.142f)},
                  clothing, .06f);
            Lathe(torso, "交领上身", Vector3.zero, new[] {-.035f,.103f,.26f,.41f,.50f,.53f},
                  new[] {new Vector2(.20f,.141f),new Vector2(.20f,.145f),new Vector2(.233f,.148f),new Vector2(.244f,.132f),
                         new Vector2(.183f,.104f),new Vector2(.075f,.061f)},
                  clothing, .025f);
            Beam(torso, "交领内衬", new Vector3(-.103f,.49f,-.095f),new Vector3(.15f,.12f,-.142f), new Vector2(.054f,.016f),textile);
            Beam(torso, "另侧衣领", new Vector3(.095f,.49f,-.096f),new Vector3(-.045f,.25f,-.151f),new Vector2(.039f,.016f),textile);
            Ring(torso,"系带",new Vector3(0,.007f,0),.147f,.016f,sash,false,1.45f);
            Ring(torso,"系带",new Vector3(0,.029f,0),.147f,.015f,sash,false,1.45f);
            Oval(torso,"系带垂结",new Vector3(.095f,.023f,-.154f),new Vector3(.09f,.069f,.065f),sash);
            Beam(torso, "布结垂条", new Vector3(.08f,.012f,-.169f), new Vector3(.13f,-.17f,-.181f), new Vector2(.041f,.021f), sash);
            Beam(torso, "布结垂条", new Vector3(.093f,.014f,-.169f), new Vector3(.034f,-.13f,-.183f), new Vector2(.037f,.018f), sash);

            if (armor)
            {
                var yoke = Group(torso, "贴身札甲", new Vector3(0,.12f,-.006f));
                for (int side = -1; side <= 1; side += 2)
                    Beam(torso,"肩带",new Vector3(side*.153f,.465f,-.074f),new Vector3(side*.16f,.12f,-.145f),new Vector2(.059f,.035f),leather);

                for (int row = 0; row < (identity == 1 || identity == 3 ? 3 : 4); row++)
                for (int col = -3; col <= 3; col++)
                {
                    float x = col * .0525f + (row % 2) * .007f;
                    float y = row * .061f + .012f;
                    float z = -.155f + x * x * 0.57f;
                    var panel = Box(yoke, "甲片", new Vector3(x, y, z), new Vector3(.053f,.067f,.025f), (row * 3 + col + identity) % 4 == 0 ? alternate : leather);
                    panel.localRotation = Quaternion.Euler(4f, col * -5.7f, 0);
                    if (identity == 0 || identity == 2)
                    {
                        Oval(yoke, "束甲铆点", new Vector3(x-.012f, y+.018f, z-.014f),new Vector3(.0064f,.0064f,.0064f),rope);
                        Oval(yoke, "束甲铆点", new Vector3(x+.012f, y+.018f, z-.014f),new Vector3(.0064f,.0064f,.0064f),rope);
                    }
                }
            }

            var arms = new Transform[2];
            var forearms = armor ? new Transform[2] : null;
            for (int index = 0; index < 2; index++)
            {
                int side = index == 0 ? -1 : 1;
                var shoulder = Group(torso, "袖肩", new Vector3(side*.218f,.398f,.008f));
                arms[index] = shoulder;
                var elbow = new Vector3(side*.095f,-.239f,-.015f);
                var wrist = new Vector3(side*.087f,-.408f,-.090f);
                Rod(shoulder,"粗麻袖上段",new Vector3(side*.027f,.015f,0),elbow,.154f,clothing);
                Oval(shoulder,"肘部褶皱",elbow,new Vector3(.157f,.158f,.158f),clothing);
                Rod(shoulder,"粗麻袖下段",elbow,wrist,.120f,clothing);
                Rod(shoulder,"袖口内压边",Vector3.Lerp(elbow,wrist,.91f),wrist,.127f,sash);
                Oval(shoulder,"露出的手",wrist+new Vector3(-side*.005f,-.046f,-.011f),new Vector3(.083f,.118f,.065f),skin);
                Oval(shoulder,"拇指",wrist+new Vector3(-side*.041f,-.043f,-.003f),new Vector3(.030f,.066f,.032f),skin);
                if (armor)
                {
                    // The imported sculpt's bent elbows sit above the procedural fallback's.
                    forearms[index] = Group(shoulder, "甲袖肘轴", new Vector3(side * .058f, -.099f, .025f));
                }
            }

            Rod(torso, "颈", new Vector3(0,.48f,-.005f), new Vector3(0,.619f,-.007f), .113f, skin);
            var head = Group(torso, "头部", new Vector3(0,.64f,-.007f));
            Oval(head,"脸",new Vector3(0,.020f,-.005f),new Vector3(.216f,.265f,.201f),skin);
            Oval(head,"下颌",new Vector3(0,-.035f,-.021f),new Vector3(.171f,.157f,.165f),skin);
            Oval(head,"鼻梁",new Vector3(0,.008f,-.093f),new Vector3(.038f,.067f,.057f),skin);
            Oval(head,"鼻尖",new Vector3(0,-.009f,-.114f),new Vector3(.039f,.026f,.034f),skin);
            Oval(head,"嘴唇",new Vector3(0,-.044f,-.099f),new Vector3(.061f,.012f,.009f),Surface("#765348"));
            if (identity == 5)
            {
                Oval(head,"后挽发髻",new Vector3(.036f,.118f,.104f),new Vector3(.16f,.15f,.19f),hair);
                Beam(head,"木簪",new Vector3(-.073f,.127f,.101f),new Vector3(.132f,.143f,.110f),new Vector2(.013f,.018f),rope);
            }
            else if (identity == 6)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(head,"双髻",new Vector3(side*.078f,.149f,.047f),new Vector3(.102f,.117f,.104f),hair);
                    Oval(head,"束髻布带",new Vector3(side*.078f,.105f,.047f),new Vector3(.094f,.029f,.093f),sash);
                }
            }
            else
                Oval(head,"发髻",new Vector3(0,.139f,.047f),new Vector3(.11f,.10f,.111f),hair);
            Oval(head,"拢起的长发",new Vector3(0,.094f,.016f),new Vector3(.218f,.145f,.197f),hair);
            if (identity == 0 || identity == 2 || identity == 4)
            {
                Oval(head,"短须",new Vector3(0,-.086f,-.070f),new Vector3(.105f,.055f,.064f),hair);
                for (int side = -1; side <= 1; side += 2)
                {
                    var whisker = Oval(head, "髭须",new Vector3(side*.025f,-.033f,-.102f),new Vector3(.049f,.012f,.011f),hair);
                    whisker.localRotation = Quaternion.Euler(0,0,side*-12);
                }
            }
            if (identity == 1 || identity == 3 || identity == 5)
                Ring(head,"发带",new Vector3(0,.072f,.012f),.090f,.012f,sash,false,1.17f);
            for (int side = -1; side <= 1; side += 2)
            {
                Oval(head,"耳廓",new Vector3(side*.101f,.008f,.006f),new Vector3(.033f,.052f,.043f),skin);
                Oval(head,"眼白",new Vector3(side*.046f,.032f,-.087f),new Vector3(.034f,.013f,.012f),Surface("#b8ab96"));
                Oval(head,"眼瞳",new Vector3(side*.046f,.032f,-.095f),new Vector3(.014f,.013f,.007f),hair);
                var brow = Oval(head,"眉",new Vector3(side*.047f,.052f,-.088f),new Vector3(.054f,.011f,.012f),hair);
                brow.localRotation = Quaternion.Euler(0,0,side*5);
            }

            var motion = actor.gameObject.AddComponent<ChapterFigureMotion>();
            motion.Configure(torso, head, arms, identity * 1.19f);
            if (identity == 0)
                motion.SetGreeting();
            if (armor)
            {
                if (ChapterArmyModel.Attach(actor, defender, torso, head, arms, forearms, legs, crested: defender || identity == 0 || identity == 2))
                {
                    motion.UseArmoredStance(legs, forearms, holdsSpear: identity == 2);
                    DressStorySoldier(actor, name);
                }
                else
                    ChapterPersonModel.Attach(actor, identity == 0 || identity == 2 ? "Veteran" : "TransportSoldier",
                        clothing.color, torso, head, arms);
            }
            ChapterNameTag.Attach(actor, head, name);
            return actor;
        }

        private void FootTraffic(ChapterStage stage)
        {
            MoveAcrossField("倒地时从近处跑过的同袍", "#575851", 1.02f, ChapterPhase.Wake, 0f, 3.2f, false,
                new Vector2(-4.3f, -5.05f), new Vector2(-.7f, -3.65f), new Vector2(2.90f, -3.20f), new Vector2(6.70f, -.3f));
            MoveAcrossField("倒地时跌跌撞撞的人影", "#544b41", .94f, ChapterPhase.Wake, 2.0f, 1.30f, true,
                new Vector2(4.2f, -.2f), new Vector2(.3f, -.7f), new Vector2(-2.3f, .35f), new Vector2(-6.8f, 1.05f));

            stage.PassingSoldier = MoveAcrossField("别队士兵 · 喊人让开", "#535850", 1.04f, ChapterPhase.Searching, 0f, 1.85f, false,
                new Vector2(7.05f, -2.7f), new Vector2(4.2f, -.8f), new Vector2(.8f, .65f), new Vector2(-2.9f, 2.9f),
                new Vector2(-6.55f, 7.15f), new Vector2(-7.85f, 8.85f), new Vector2(-14.4f, 10.5f),
                new Vector2(-30.3f, 9.7f)).transform;
            MoveAcrossField("退下的人 · 脚步吃重", "#655345", .96f, ChapterPhase.Searching, .85f, 1.17f, true,
                new Vector2(-2.05f, 6.75f), new Vector2(-3.3f, 5.9f), new Vector2(-4.85f, 5.2f),
                new Vector2(-6.05f, 5.0f), new Vector2(-10.0f, 5.45f), new Vector2(-19.6f, 4.55f), new Vector2(-33.2f, 2.7f));

            // The first file cuts across the raised way and continues toward the distant wall.
            MoveAcrossField("从右翼跑回的同袍", "#62504a", 1.05f, ChapterPhase.Searching, 4.8f, 1.96f, false,
                new Vector2(-25.2f, 16.7f), new Vector2(-17.3f, 21.9f), new Vector2(-11.6f, 24.9f),
                new Vector2(-3.8f, 29.45f), new Vector2(-1.8f, 37.9f), new Vector2(-5.8f, 63.1f), new Vector2(-12.1f, 80.4f));
            MoveAcrossField("沿外沿掉队的人影", "#534a43", .97f, ChapterPhase.Searching, 8.7f, 1.65f, false,
                new Vector2(-24.1f, 15.8f), new Vector2(-16.1f, 20.3f), new Vector2(-10.5f, 23.75f),
                new Vector2(-3.5f, 28.1f), new Vector2(-.1f, 33.4f), new Vector2(-4.8f, 62.3f), new Vector2(-10.5f, 77.4f));
            MoveAcrossField("东侧 · 扶旗离开的人", "#4d5656", 1.04f, ChapterPhase.Searching, 4.2f, .74f, false,
                new Vector2(stage.WrongFlagD.position.x, stage.WrongFlagD.position.z), new Vector2(30.4f, 46.7f),
                new Vector2(32.6f, 49.25f), new Vector2(34.2f, 52.3f)).CarryStandard(stage.WrongFlagD);

            // The blue coats and the wheel tracks take a different line to the transport standard.
            MoveAcrossField("运送队 · 顺车辙向横纹旗靠拢", "#304f55", 1.03f, ChapterPhase.Searching, 2.8f, 1.42f, false,
                new Vector2(6.4f, 9.7f), new Vector2(12.7f, 15.7f), new Vector2(17.65f, 20.8f),
                new Vector2(19.1f, 32.95f), new Vector2(18.5f, 41.7f), new Vector2(15.8f, 51.4f),
                new Vector2(14.9f, 61.6f), new Vector2(14.3f, 73.4f));
            MoveAcrossField("运送队 · 沿土埂收向辎车", "#435e66", .99f, ChapterPhase.Searching, 9.2f, 1.55f, false,
                new Vector2(-7.9f, 12.6f), new Vector2(-9.7f, 19.3f), new Vector2(-10.6f, 28.1f),
                new Vector2(-6.0f, 39.0f), new Vector2(-4.7f, 43.2f), new Vector2(3.1f, 43.6f),
                new Vector2(12.2f, 44.7f), new Vector2(12.1f, 51.4f),
                new Vector2(13.55f, 61.6f), new Vector2(13.1f, 73.9f));
            MoveAcrossField("烟后向前的身影", "#454c4b", 1.03f, ChapterPhase.Searching, 0f, 2.18f, false,
                new Vector2(-18.5f, 41.2f), new Vector2(-12.1f, 46.3f), new Vector2(-6.4f, 53.1f),
                new Vector2(-5.0f, 58.6f), new Vector2(-11.8f, 72.7f), new Vector2(-17.4f, 92.3f));
            MoveAcrossField("东侧烟后迟到的身影", "#514f46", .95f, ChapterPhase.Searching, 15.7f, 1.82f, false,
                new Vector2(30.8f, 35.8f), new Vector2(24.5f, 39.9f), new Vector2(22.4f, 48.2f),
                new Vector2(23.7f, 61.8f), new Vector2(25.8f, 82.9f));
            MoveAcrossField("远处断续的身影", "#484d4c", 1.02f, ChapterPhase.Searching, 22.4f, 2.04f, false,
                new Vector2(-29.5f, 43.5f), new Vector2(-20.4f, 42.65f), new Vector2(-17.6f, 48.75f),
                new Vector2(-14.8f, 60.3f), new Vector2(-14.2f, 82.7f));

            RestingFigure("路边 · 坐倒喘息的同袍", -3.5f, -4.6f, 19f, "#665747", false);
            RestingFigure("路边 · 俯身查看的同袍", -4.24f, -3.95f, 238f, "#4d5754", true);
            RestingFigure("左旗外 · 伏低身子的同袍", -14.85f, 20.2f, -72f, "#635546", true);
            RestingFigure("断栅外 · 跪地缓气的同袍", 23.4f, 24.6f, -41f, "#554842", true);
            RestingFigure("前列竖纹旗边 · 看向城下的士兵", -5.8f, 56.85f, 61f, "#505451", false);
        }

        private ChapterDistantMarch MoveAcrossField(string name, string coat, float height, ChapterPhase cue, float delay, float speed,
                                                  bool favorsLeg, params Vector2[] route)
        {
            var samples = new System.Collections.Generic.List<Vector3>();
            for (int i = 1; i < route.Length; i++)
            {
                Vector2 a = route[i - 1];
                Vector2 b = route[i];
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / .48f);
                for (int step = i == 1 ? 0 : 1; step <= steps; step++)
                {
                    Vector2 point = Vector2.Lerp(a, b, step / (float)steps);
                    samples.Add(new Vector3(point.x, Elevation(point.x, point.y), point.y));
                }
            }

            Transform actor = FieldFigure(name, samples[0], height, coat, out var torso, out var legs, out var arms,
                                          out var forearms, out var shoes, useRevisedModel: true);
            var movement = actor.gameObject.AddComponent<ChapterDistantMarch>();
            movement.Configure(samples.ToArray(), cue, delay, speed, favorsLeg, torso, legs, arms, forearms, shoes);
            return movement;
        }

        private void RestingFigure(string name, float x, float z, float turn, string coat, bool kneeling)
        {
            Transform actor = FieldFigure(name, new Vector3(x, Elevation(x, z) + .04f, z), .99f, coat,
                out var torso, out var legs, out var arms, out _, out _, useRevisedModel: true);
            actor.localRotation = Quaternion.Euler(0f, turn, 0f);
            torso.localPosition = new Vector3(0f, kneeling ? .42f : .26f, kneeling ? -.12f : 0f);
            torso.localRotation = Quaternion.Euler(kneeling ? -31f : -11f, 0f, kneeling ? 4f : -9f);
            legs[0].localPosition = new Vector3(-.12f, kneeling ? .41f : .25f, 0f);
            legs[1].localPosition = new Vector3(.12f, kneeling ? .41f : .25f, 0f);
            legs[0].localRotation = Quaternion.Euler(kneeling ? -12f : 77f, 0f, -14f);
            legs[1].localRotation = Quaternion.Euler(kneeling ? 57f : 69f, 0f, 12f);
            for (int i = 0; i < legs.Length; i++)
            {
                var shin = legs[i].GetChild(1);
                float knee = kneeling ? (i == 0 ? -76f : -46f) : -14f;
                shin.localRotation = Quaternion.Euler(knee, 0f, 0f);
            }
            if (actor.GetComponent<ChapterArmyModel>() != null)
            {
                arms[0].localRotation = Quaternion.Euler(kneeling ? 7f : 22f, -7f, 8f);
                arms[1].localRotation = Quaternion.Euler(kneeling ? 12f : 14f, 9f, -16f);
            }
            else
            {
                arms[0].localRotation = Quaternion.Euler(kneeling ? 24f : 45f, -7f, -9f);
                arms[1].localRotation = Quaternion.Euler(kneeling ? 39f : 31f, 11f, 10f);
            }
        }

        private Transform FieldFigure(string name, Vector3 position, float height, string coatColor, out Transform torso,
                                      out Transform[] legs, out Transform[] arms, out Transform[] forearms, out Transform[] shoes,
                                      bool useRevisedModel = false)
        {
            var figure = Group(battlefield, name, position);
            figure.localScale = Vector3.one * height;
            var cloth = Cloth(coatColor);
            var legging = Cloth("#4a443b");
            var boot = Surface("#3f3933", woodGrain);
            var face = Surface("#a47c60", paperGrain);
            var hair = Surface("#39373a");
            var leather = Surface("#4c4137", woodGrain, .16f);
            torso = Group(figure, "腰以上", Vector3.up * .70f);
            Lathe(torso, "束腰布衣", Vector3.zero, new[] {-.11f,.12f,.44f,.68f,.76f},
                  new[] {new Vector2(.255f,.15f),new Vector2(.208f,.16f),new Vector2(.21f,.16f),
                         new Vector2(.22f,.14f),new Vector2(.07f,.07f)}, cloth, .02f, 12);
            var head = Group(torso, "束发的头", new Vector3(0f, .84f, -.016f));
            Oval(head, "脸颊", Vector3.zero, new Vector3(.205f,.257f,.203f), face);
            Oval(head, "头发", new Vector3(0,.082f,.025f), new Vector3(.214f,.145f,.197f), hair);
            Oval(head, "束发", new Vector3(.016f,.157f,.045f), new Vector3(.123f,.09f,.124f), hair);
            Beam(torso, "斜系带", new Vector3(-.168f,.66f,-.095f), new Vector3(.145f,.21f,-.145f),
                new Vector2(.073f,.032f), leather);
            Beam(torso, "束腰革带", new Vector3(-.203f,.105f,-.118f), new Vector3(.203f,.105f,-.118f),
                new Vector2(.043f,.045f), leather);
            var smallVest = Box(torso, "磨损的皮衣", new Vector3(.032f, .42f, -.13f),
                new Vector3(.31f, .27f, .055f), leather);
            smallVest.localRotation = Quaternion.Euler(4f, -2f, -6f);

            legs = new Transform[2];
            arms = new Transform[2];
            forearms = new Transform[2];
            shoes = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                legs[i] = Group(figure, "大腿", new Vector3(side*.116f,.70f,0f));
                Rod(legs[i], "布裤", Vector3.zero, new Vector3(0,-.32f,.01f), .164f, legging);
                var shin = Group(legs[i], "小腿", new Vector3(0,-.32f,.01f));
                Rod(shin, "行縢", Vector3.zero, new Vector3(0,-.30f,0f), .133f, legging);
                shoes[i] = Oval(shin, "鞋履", new Vector3(0,-.305f,-.053f), new Vector3(.16f,.14f,.27f), boot);
                arms[i] = Group(torso, "肩袖", new Vector3(side*.20f,.64f,.014f));
                var elbow = new Vector3(side*.075f,-.23f,-.016f);
                var wrist = new Vector3(side*.078f,-.369f,-.143f);
                Rod(arms[i], "上袖", Vector3.zero, elbow, .127f, cloth);
                forearms[i] = Group(arms[i], "肘与前臂", elbow);
                Rod(forearms[i], "下袖", Vector3.zero, wrist - elbow, .115f, cloth);
                Oval(forearms[i], "手", wrist - elbow + new Vector3(0,-.039f,-.017f), new Vector3(.079f,.105f,.063f), face);
            }
            if (useRevisedModel)
            {
                // Match the imported armor's section seams before mounting its rigid pieces.
                arms[0].localPosition = new Vector3(-.195f, .620f, .017f);
                arms[1].localPosition = new Vector3(.196f, .620f, .003f);
                forearms[0].localPosition = new Vector3(-.050f, -.141f, .021f);
                forearms[1].localPosition = new Vector3(.066f, -.137f, -.064f);
                for (int side = 0; side < legs.Length; side++)
                {
                    legs[side].localPosition = new Vector3((side * 2 - 1) * .092f, .686f, .017f);
                    legs[side].GetChild(1).localPosition = new Vector3(0f, -.320f, 0f);
                }
                if (!ChapterArmyModel.Attach(figure, false, torso, head, arms, forearms, legs))
                {
                    Color coat = cloth.color;
                    ChapterPersonModel.Attach(figure, coat.r > coat.g ? "TransportSoldier" : "Veteran", coat,
                        torso, head, arms, forearms, legs);
                }
                else if (name == "别队士兵 · 喊人让开")
                {
                    Transform bow = ArmyWeapon("RecurveBow", "别队士兵 · 背负反曲弓", torso,
                        new Vector3(.065f, .37f, .218f), Quaternion.Euler(0f, 180f, -24f));
                    figure.GetComponent<ChapterArmyModel>().IncludeAccessory(bow);
                }
            }
            ChapterNameTag.Attach(figure, head, name);
            return figure;
        }

        private void Hand(Transform owner, Vector3 palm, Vector3 back, Material sleeve, Material skin)
        {
            var palmDirection = (palm-back).normalized;
            var basis = Vector3.Cross(Vector3.up, palmDirection).normalized;
            var wrist = palm - palmDirection * .087f;
            Rod(owner,"陈安 · 袖管",back,wrist,.13f,sleeve);
            Rod(owner,"陈安 · 手腕",wrist,palm,.072f,skin);
            var shape = Oval(owner,"陈安 · 手掌",palm,new Vector3(.122f,.048f,.177f),skin);
            shape.localRotation = Quaternion.LookRotation(palmDirection);
            for (int digit = 0; digit < 4; digit++)
            {
                var basePlace = palm + basis*(digit - 1.6f)*.024f + palmDirection*.058f;
                var end = basePlace + palmDirection*(digit == 2 ? .091f : .071f) + Vector3.down*.021f;
                Rod(owner,"手指",basePlace, end,.020f,skin);
                Oval(owner,"指尖",end,new Vector3(.022f,.022f,.027f),skin);
            }
            Rod(owner,"拇指",palm-basis*.040f,palm-basis*.085f+palmDirection*.043f,.032f,skin);
        }

        private void FieldHands()
        {
            var skin = Surface("#a7846d", paperGrain, .22f);
            var hand = Group(battlefield, "陈安 · 撑地的手", Vector3.zero);
            Hand(hand, new Vector3(-.19f,.059f,-4.80f), new Vector3(-.35f,.10f,-5.36f), Cloth("#3f515b"), skin);
            Oval(hand,"擦伤处",new Vector3(-.155f,.087f,-4.78f),new Vector3(.028f,.007f,.054f),Surface("#75554b",paperGrain));
        }

        private Transform Flag(Transform parent, string name, Vector3 position, float poleHeight, float width, float height,
                               string color, int shape, float phase)
        {
            var stand = Group(parent, name, position);
            stand.localRotation = Quaternion.Euler(0, shape == 0 ? -9f : shape == 1 ? 14f : -19f, 0);
            float poleWidth = Mathf.Max(.075f, poleHeight * .014f);
            Rod(stand,"旌旗木杆",Vector3.zero,new Vector3(-.10f,poleHeight,0),poleWidth,timberDark);
            Rod(stand,"束旗绳",new Vector3(-.10f,poleHeight-.09f,0),new Vector3(-.093f,poleHeight-.20f,0),poleWidth + .022f,rope);
            Rod(stand,"束旗绳",new Vector3(-.078f,poleHeight-height+.03f,0),new Vector3(-.078f,poleHeight-height-.11f,0),poleWidth + .020f,rope);
            var flutterRoot = Group(stand, "随风织旗", new Vector3(-.075f,poleHeight-.13f,0));
            var material = Cloth(color);
            if (shape == 0)
            {
                var mark = new Texture2D(96, 96, TextureFormat.RGBA32, true) { name = "本队旗 · 宽横纹" };
                var materialColor = ColorOf(color);
                var stripe = ColorOf("#dbd2bd");
                var pixels = new Color[96 * 96];
                for (int y = 0; y < 96; y++)
                for (int x = 0; x < 96; x++)
                {
                    float variation = .91f + Mathf.PerlinNoise(x *.21f + 11f,y *.19f)*.10f + Between(-.067f,.067f);
                    bool pale = y >= 37 + Mathf.RoundToInt(Mathf.Sin(x*.078f)) && y <= 62;
                    Color chosen = pale ? stripe : materialColor;
                    if (x < 4 || x >= 92 || y < 3 || y > 92)
                        variation *= .83f;
                    pixels[y*96+x] = chosen * variation;
                    pixels[y*96+x].a = 1;
                }
                mark.SetPixels(pixels);
                mark.Apply(true, true);
                mark.wrapMode = TextureWrapMode.Clamp;
                mark.anisoLevel = 4;
                material = Surface("#ffffff",mark,.11f);
            }
            var flag = flutterRoot.gameObject.AddComponent<ChapterBannerWind>();
            flag.Configure(width,height,phase,shape,material);
            return stand;
        }
    }
}
