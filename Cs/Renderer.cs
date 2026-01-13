using ClickableTransparentOverlay;
using Cs;
using ImGuiNET;
using KeyAuth; // KeyAuth kütüphanesini ekle
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Cs
{
    internal class Renderer : Overlay
    {
        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private float yOffset = 20;
        public Vector2 screeenSize = new Vector2(1920, 1080);

        private ConcurrentQueue<Entity> entities = new ConcurrentQueue<Entity>();
        private Entity localPlayer = new Entity();
        private readonly object entityLock = new object();

        // ---- Login için eklenenler ----
        private string username = "";
        private string password = "";
        private bool isLoggedIn = false;

        const int SW_HIDE = 0;
        const int SW_SHOW = 5;



        // KeyAuth API
        private static api KeyAuthApp = new api(
            name: "ArdaMagicCheats",   // kendi app name
            ownerid: "F8oExz78mU",    // kendi owner id
            secret: "96a53f1a67c93b696a4621d4e0fb0dcb65139981ee79bae6411771b7ec1315ec",   // kendi secret
            version: "3.6"
        );

        public Vector3 lastPunch = new Vector3(0, 0, 0);
        public Vector3 lastAimOffset = new Vector3(0, 0, 0);


        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, int dwExtraInfo);

        public int burstShots = 3;
        public int burstDelay = 50;
        public bool triggerTeamCheck = true;
        public int triggerDelay = 0;
        private float snaplinePos = 0.0f; // snapline pos
        private bool enableEsp = true;
        private bool enableBones = false;
        private bool enableName = false;
        private bool enableName1 = false;
        private bool enableDistance = false;
        private bool enableVisibilityCheck = false;
        public bool aimOnTeam = false;
        private bool weaponEsp = false;
        public bool aimbot = false;
        public bool aimbotV2 = false;
        public bool triggerbot = false;
        public bool burstMode = false;
        public bool glowesp = false;
        public bool skinchanger = false;
        public bool aimOnlyOnSpotted = false;
        private bool box = false;
        private bool drawLine = false;
        private bool EspFillBox = false;
        private bool EnableHealth = false;
        private float boxThickness = 4.0f;
        bool showWindow = true;
        public bool autoShoot = false;
        public int autoShootDelay = 50;
        public int aimBone = 0;
        public bool showMenu = true;
        public int HideMenuKey = 0x2D; // INSERT
        string[] aimbotTypes = { "None", "Legit", "Rage" };
        int selectedAimbotType = 0; // 0 = None, 1 = Legit, 2 = Rage



        private bool hideMenuPressed = false;

        public bool rcs = false;
        public float rcsStrength = 1.0f;

        private float boneThickness = 4;

        public bool waitingForKey = false;
        public bool hideMenuWaitingForKey = false;
        public int aimHotkey = 0x01; // Default = LMB
        public int triggerKey = 0x33; // Default = LMB
        public string aimHotkeyName = "None";
        public string TriggerhotkeyName = "None";
        public string HideMenuHotkeyName = "None";

        public int FovChanger = 60;

        public bool useAimFov = false;
        public bool enableFovChanger = false;

        public Vector4 circleColor = new Vector4(1, 1, 1, 0.5f);
        private Vector4 enemyColor = new Vector4(1, 1, 1, 1);
        private Vector4 BoxColor = new Vector4(1, 1, 1, 1);
        private Vector4 teamColor = new Vector4(1, 1, 1, 1);
        private Vector4 barColor = new Vector4(0, 1, 0, 1);
        private Vector4 nameColor = new Vector4(1, 1, 1, 1);
        private Vector4 distanceColor = new Vector4(1, 1, 1, 1);
        private Vector4 hiddenColor = new Vector4(1, 1, 1, 1);
        private Vector4 BoneColor = new Vector4(1, 1, 1, 1);
        private Vector4 fillColor = new Vector4(0.3f, 0.3f, 0.3f, 0.4f); // white transparent
        public float FOV = 50;



        void ApplyStyle()
        {
            var style = ImGui.GetStyle();
            var colors = style.Colors;

            // Genel stil ayarları
            style.WindowPadding = new Vector2(8, 8);
            style.FramePadding = new Vector2(4, 3);
            style.CellPadding = new Vector2(4, 2);
            style.ItemSpacing = new Vector2(8, 4);
            style.ItemInnerSpacing = new Vector2(4, 4);
            style.TouchExtraPadding = new Vector2(0, 0);
            style.IndentSpacing = 21.0f;
            style.ScrollbarSize = 14.0f;
            style.GrabMinSize = 12.0f;

            style.WindowBorderSize = 1.0f;
            style.ChildBorderSize = 1.0f;
            style.PopupBorderSize = 1.0f;
            style.FrameBorderSize = 0.0f;
            style.TabBorderSize = 0.0f;

            style.WindowRounding = 6.0f;
            style.ChildRounding = 6.0f;
            style.FrameRounding = 3.0f;
            style.PopupRounding = 6.0f;
            style.ScrollbarRounding = 9.0f;
            style.GrabRounding = 3.0f;
            style.TabRounding = 4.0f;

            colors[(int)ImGuiCol.Text] = new Vector4(0.90f, 0.90f, 0.90f, 1.00f);
            colors[(int)ImGuiCol.TextDisabled] = new Vector4(0.60f, 0.60f, 0.60f, 1.00f);
            colors[(int)ImGuiCol.WindowBg] = new Vector4(0.09f, 0.09f, 0.09f, 0.94f);
            colors[(int)ImGuiCol.ChildBg] = new Vector4(0.11f, 0.11f, 0.11f, 1f);
            colors[(int)ImGuiCol.PopupBg] = new Vector4(0.11f, 0.11f, 0.11f, 0.94f);
            colors[(int)ImGuiCol.Border] = new Vector4(0.27f, 0.27f, 0.27f, 0.50f);
            colors[(int)ImGuiCol.BorderShadow] = new Vector4(0.00f, 0.00f, 0.00f, 0.00f);
            colors[(int)ImGuiCol.FrameBg] = new Vector4(0.20f, 0.20f, 0.20f, 0.54f);
            colors[(int)ImGuiCol.FrameBgHovered] = new Vector4(0.27f, 0.27f, 0.27f, 0.54f);
            colors[(int)ImGuiCol.FrameBgActive] = new Vector4(0.32f, 0.32f, 0.32f, 0.54f);
            colors[(int)ImGuiCol.TitleBg] = new Vector4(0.12f, 0.12f, 0.12f, 1.00f);
            colors[(int)ImGuiCol.TitleBgActive] = new Vector4(0.12f, 0.12f, 0.12f, 1.00f);
            colors[(int)ImGuiCol.TitleBgCollapsed] = new Vector4(0.12f, 0.12f, 0.12f, 1.00f);
            colors[(int)ImGuiCol.MenuBarBg] = new Vector4(0.14f, 0.14f, 0.14f, 1.00f);
            colors[(int)ImGuiCol.ScrollbarBg] = new Vector4(0.05f, 0.05f, 0.05f, 0.54f);
            colors[(int)ImGuiCol.ScrollbarGrab] = new Vector4(0.34f, 0.34f, 0.34f, 0.54f);
            colors[(int)ImGuiCol.ScrollbarGrabHovered] = new Vector4(0.40f, 0.40f, 0.40f, 0.54f);
            colors[(int)ImGuiCol.ScrollbarGrabActive] = new Vector4(0.45f, 0.45f, 0.45f, 0.54f);
            colors[(int)ImGuiCol.CheckMark] = new Vector4(0.61f, 0.61f, 0.61f, 1.00f);
            colors[(int)ImGuiCol.SliderGrab] = new Vector4(0.61f, 0.61f, 0.61f, 1.00f);
            colors[(int)ImGuiCol.SliderGrabActive] = new Vector4(0.66f, 0.66f, 0.66f, 1.00f);
            colors[(int)ImGuiCol.Button] = new Vector4(0.20f, 0.20f, 0.20f, .34f);
            colors[(int)ImGuiCol.ButtonHovered] = new Vector4(0.27f, 0.27f, 0.27f, 0.54f);
            colors[(int)ImGuiCol.ButtonActive] = new Vector4(0.32f, 0.32f, 0.32f, 0.54f);
            colors[(int)ImGuiCol.Header] = new Vector4(0.20f, 0.20f, 0.20f, 0.54f);
            colors[(int)ImGuiCol.HeaderHovered] = new Vector4(0.27f, 0.27f, 0.27f, 0.54f);
            colors[(int)ImGuiCol.HeaderActive] = new Vector4(0.32f, 0.32f, 0.32f, 0.54f);
            colors[(int)ImGuiCol.Separator] = new Vector4(0.27f, 0.27f, 0.27f, 0.50f);
            colors[(int)ImGuiCol.SeparatorHovered] = new Vector4(0.32f, 0.32f, 0.32f, 0.54f);
            colors[(int)ImGuiCol.SeparatorActive] = new Vector4(0.37f, 0.37f, 0.37f, 0.54f);
            colors[(int)ImGuiCol.ResizeGrip] = new Vector4(0.28f, 0.28f, 0.28f, 0.29f);
            colors[(int)ImGuiCol.ResizeGripHovered] = new Vector4(0.44f, 0.44f, 0.44f, 0.29f);
            colors[(int)ImGuiCol.ResizeGripActive] = new Vector4(0.50f, 0.50f, 0.50f, 0.29f);
            colors[(int)ImGuiCol.Tab] = new Vector4(0.15f, 0.15f, 0.15f, 0.86f);
            colors[(int)ImGuiCol.TabHovered] = new Vector4(0.25f, 0.25f, 0.25f, 0.86f);
            colors[(int)ImGuiCol.TabActive] = new Vector4(0.20f, 0.20f, 0.20f, 1.00f);
            colors[(int)ImGuiCol.TabUnfocused] = new Vector4(0.10f, 0.10f, 0.10f, 0.97f);
            colors[(int)ImGuiCol.TabUnfocusedActive] = new Vector4(0.15f, 0.15f, 0.15f, 1.00f);
            colors[(int)ImGuiCol.PlotLines] = new Vector4(0.61f, 0.61f, 0.61f, 1.00f);
            colors[(int)ImGuiCol.PlotLinesHovered] = new Vector4(1.00f, 0.43f, 0.35f, 1.00f);
            colors[(int)ImGuiCol.PlotHistogram] = new Vector4(0.90f, 0.70f, 0.00f, 1.00f);
            colors[(int)ImGuiCol.PlotHistogramHovered] = new Vector4(1.00f, 0.60f, 0.00f, 1.00f);
            colors[(int)ImGuiCol.TableHeaderBg] = new Vector4(0.19f, 0.19f, 0.20f, 1.00f);
            colors[(int)ImGuiCol.TableBorderStrong] = new Vector4(0.31f, 0.31f, 0.35f, 1.00f);
            colors[(int)ImGuiCol.TableBorderLight] = new Vector4(0.23f, 0.23f, 0.25f, 1.00f);
            colors[(int)ImGuiCol.TableRowBg] = new Vector4(0.00f, 0.00f, 0.00f, 0.00f);
            colors[(int)ImGuiCol.TableRowBgAlt] = new Vector4(1.00f, 1.00f, 1.00f, 0.06f);
            colors[(int)ImGuiCol.TextSelectedBg] = new Vector4(0.26f, 0.59f, 0.98f, 0.35f);
            colors[(int)ImGuiCol.DragDropTarget] = new Vector4(1.00f, 1.00f, 0.00f, 0.90f);
            colors[(int)ImGuiCol.NavHighlight] = new Vector4(0.26f, 0.59f, 0.98f, 1.00f);
            colors[(int)ImGuiCol.NavWindowingHighlight] = new Vector4(1.00f, 1.00f, 1.00f, 0.70f);
            colors[(int)ImGuiCol.NavWindowingDimBg] = new Vector4(0.80f, 0.80f, 0.80f, 0.20f);
            colors[(int)ImGuiCol.ModalWindowDimBg] = new Vector4(0.80f, 0.80f, 0.80f, 0.35f);
        }


        ImDrawListPtr drawList;
        int activeTab = 1;



        protected override void Render()
        {
            ApplyStyle();
            // MENU HIDE / SHOW (INSERT)
            if ((GetAsyncKeyState(HideMenuKey) & 0x8000) != 0)
            {
                if (!hideMenuPressed)
                {
                    showMenu = !showMenu;
                    hideMenuPressed = true;
                }
            }
            else
            {
                hideMenuPressed = false;
            }


            if (!isLoggedIn)
            {
                var handle = GetConsoleWindow();
                ShowWindow(handle, SW_HIDE);

                ReplaceFont("C:\\Windows\\Fonts\\arialbd.TTF", 16, FontGlyphRangeType.English);

                Vector2 windowSize = new Vector2(400, 250);
                Vector2 windowPos = new Vector2((screeenSize.X - windowSize.X) / 2, (screeenSize.Y - windowSize.Y) / 2);

                ImGui.SetNextWindowSize(windowSize, ImGuiCond.Always);
                ImGui.SetNextWindowPos(windowPos, ImGuiCond.Always);
                ImGui.Begin("MAGIC CHEATS CS2", ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar);

                // --- Başlık ---
                ImGui.SetCursorPosX((windowSize.X - ImGui.CalcTextSize("MAGIC CHEATS CS2").X) / 2);
                ImGui.TextColored(new Vector4(1f, 0.6f, 0f, 1f), "MAGIC CHEATS CS2");
                ImGui.Spacing();
                ImGui.Spacing();

                Vector2 inputSize = new Vector2(260, 36);

                // Username
                ImGui.SetCursorPosX((windowSize.X - inputSize.X) / 2);
                ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 8.0f);
                ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(0.15f, 0.15f, 0.15f, 1f));
                ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(0.5f, 0.5f, 0.5f, 1f));
                ImGui.InputText("##username", ref username, 50);
                ImGui.PopStyleColor(2);
                ImGui.PopStyleVar();
                ImGui.Spacing();

                // Password
                ImGui.SetCursorPosX((windowSize.X - inputSize.X) / 2);
                ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 8.0f);
                ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(0.15f, 0.15f, 0.15f, 1f));
                ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(0.5f, 0.5f, 0.5f, 1f));
                ImGui.InputText("##password", ref password, 50, ImGuiInputTextFlags.Password);
                ImGui.PopStyleColor(2);
                ImGui.PopStyleVar();
                ImGui.Spacing();
                ImGui.Spacing();

                // Login Butonu
                Vector2 buttonSize = new Vector2(180, 36);
                ImGui.SetCursorPosX((windowSize.X - buttonSize.X) / 2);
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(1f, 0.5f, 0f, 1f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(1f, 0.65f, 0.25f, 1f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(1f, 0.4f, 0f, 1f));

                if (ImGui.Button("Login", buttonSize))
                {
                    KeyAuthApp.init();
                    KeyAuthApp.login(username, password);
                    if (KeyAuthApp.response.success)
                        isLoggedIn = true;
                    else
                        Console.WriteLine("Login Failed: " + KeyAuthApp.response.message);
                }
                ImGui.PopStyleColor(3);
                ImGui.Spacing();
                ImGui.Spacing();

                // Alt bilgi
                ImGui.SetCursorPosX((windowSize.X - ImGui.CalcTextSize("Developer by luciviq3439").X) / 2);
                ImGui.TextColored(new Vector4(0.6f, 0.6f, 0.6f, 1f), "Developer by luciviq3439");

                ImGui.End();
                return; // Login başarılı olana kadar menü çizme
            }



            Vector2 sizes = new Vector2(690, 460);
            ImGui.SetWindowSize(sizes);

            if (showMenu)
            {
                ImGui.Begin("MAGIC CHEATS",
                    ImGuiWindowFlags.NoResize |
                    ImGuiWindowFlags.NoTitleBar |
                    ImGuiWindowFlags.MenuBar |
                    ImGuiWindowFlags.NoScrollbar |
                    ImGuiWindowFlags.NoScrollWithMouse
                );

                var draw = ImGui.GetForegroundDrawList(); // Foreground olmalı
                var pos = ImGui.GetWindowPos();
                var size = ImGui.GetWindowSize();

                draw.AddLine(
                new Vector2(pos.X, pos.Y),              // sol üst köşe
                new Vector2(pos.X + size.X, pos.Y),      // sağ üst köşe
                ImGui.GetColorU32(new Vector4(1f, 0.5f, 0f, 1f)), // TURUNCU
                1f // kalınlık
                );





                ReplaceFont("C:\\Windows\\Fonts\\arialbd.TTF", 14, FontGlyphRangeType.English);


                if (ImGui.BeginMenuBar())
                {

                    ImGui.SetCursorPosX(605);
                    if (ImGui.Button("-", new Vector2(20, 20)))
                    {
                        sizes = new Vector2(690, 20);
                        ImGui.SetWindowSize(sizes);
                    }
                    else if (ImGui.Button("+", new Vector2(20, 20)))
                    {
                        sizes = new Vector2(690, 460);
                        ImGui.SetWindowSize(sizes);
                    }
                    else if (ImGui.Button("x", new Vector2(20, 20)))
                    {
                        Environment.Exit(0);
                    }


                    ImGui.SetCursorPosX(315);
                    ImGui.Text("MAGIC CHEATS");
                    ImGui.EndMenuBar();
                }

                var style = ImGui.GetStyle();
                var colors = style.Colors;

                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 5f);
                ImGui.BeginChild("LeftTabs", new Vector2(170, 0), ImGuiChildFlags.None);

                //TABS

                string text = "Dev @Luciviq3439";

                // ➜ SADECE BUNU DEĞİŞTİR
                float offsetX = 20f;   // - sola, + sağa

                ImGui.SetWindowFontScale(1.1f);
                float windowWidth = ImGui.GetWindowWidth();

                // mevcut cursor pozisyonunu al
                float originalX = ImGui.GetCursorPosX();

                // orijinal pozisyon + offset
                ImGui.SetCursorPosX(originalX + offsetX);

                ImGui.Text(text);

                ImGui.SetWindowFontScale(1.0f);



                // Separator (Luciviq yazısının altı)
                ImGui.Spacing();

                float startX = ImGui.GetCursorScreenPos().X + 10f;
                float endX = startX + windowWidth - 20f;
                float y = ImGui.GetCursorScreenPos().Y;

                ImGui.GetWindowDrawList().AddLine(
                    new Vector2(startX, y),
                    new Vector2(endX, y),
                    ImGui.GetColorU32(new Vector4(1f, 0.5f, 0f, 1f)), // ALTIN / TURUNCU
                    1.0f
                );

                ImGui.Dummy(new Vector2(0, 10)); // aşağı boşluk


                //Rage Wallhack-Aimbot
                ImGui.SetCursorPosX(5);
                if (ImGui.Button("Aimbot", new Vector2(160, 35)))
                {
                    activeTab = 1;
                }
                ImGui.PopStyleColor();

                ImGui.SetCursorPosX(5);
                if (ImGui.Button("Visuals", new Vector2(160, 35)))
                {
                    activeTab = 2;
                }


                ImGui.SetCursorPosX(5);
                if (ImGui.Button("Misc", new Vector2(160, 35)))
                {
                    activeTab = 3;
                }


                ImGui.SetCursorPosX(5);
                if (ImGui.Button("Colors", new Vector2(160, 35)))
                {
                    activeTab = 4;
                }

                ImGui.SetCursorPosX(5);
                if (ImGui.Button("Settings", new Vector2(160, 35)))
                {
                    activeTab = 5;
                }




                ImGui.EndChild();
                ImGui.SameLine();


                ImGui.SameLine();


                colors[(int)ImGuiCol.ChildBg] = new Vector4(0.11f, 0.11f, 0.11f, 1f);
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 10f);
                ImGui.BeginChild("MainPanel", new Vector2(475, 00));

                switch (activeTab)
                {
                    case 1:
                        WallhackTab();
                        break;

                    case 2:
                        AimbotTab();
                        break;

                    case 3:
                        triggerLegit();
                        break;

                    case 4:
                        VisualFovLegit();
                        break;

                    case 5:
                        VisualSnaplineLegit();
                        break;

                    case 6:
                        MiscTab();
                        break;

                    case 7:
                        Environment.Exit(0);
                        break;
                }

                

                ImGui.EndChild();




                DrawOverlay(screeenSize);
                drawList = ImGui.GetWindowDrawList();

                if (useAimFov)
                {
                    drawList.AddCircle(new Vector2(screeenSize.X / 2, screeenSize.Y / 2), FOV, ImGui.ColorConvertFloat4ToU32(circleColor));
                }

                ImGui.End();


                if (enableEsp)
                {
                    foreach (Entity entity in entities)
                    {
                        if (EntityOnSceen(entity))
                        {
                            DrawHealthBar(entity);
                            if (box) DrawBox(entity);
                            if (drawLine) DrawHeadLine(entity);
                            DrawNameAndWeapon(entity);
                            DrawName(entity, 0);
                            DrawDistance(entity);
                            if (EspFillBox) DrawFillBox(entity);
                            ScopedCheck(entity);
                            if (enableBones && entity.team != localPlayer.team) DrawBones(entity);
                        }
                    }
                }
            }
        }





        bool EntityOnSceen(Entity entity)
        {
            if (entity.position2d.X > 0 && entity.position2d.X < screeenSize.X && entity.position2d.Y > 0 && entity.position2d.Y < screeenSize.Y)
            {
                return true;
            }
            return false;
        }


        private void WallhackTab()
        {
            ImGui.GetStyle().FramePadding = new Vector2(4, 4);

            ImGui.Spacing();
            ImGui.SeparatorText("");
            ImGui.SetCursorPosX(10);

            ImGui.SetCursorPosX(10);
            ImGui.Text("Aimbot Type");

            ImGui.SetCursorPosX(10);
            ImGui.Combo("##AimbotType", ref selectedAimbotType, aimbotTypes, aimbotTypes.Length);


            ImGui.SameLine();

          

            if (selectedAimbotType == 0) // None
            {
                aimbotV2 = false;
                aimbot = false;
            }
            else if (selectedAimbotType == 1) // Legit
            {
                aimbotV2 = true;
                aimbot = false;
            }
            else if (selectedAimbotType == 2) // Rage
            {
                aimbot = true;
                aimbotV2 = false;
            }


            if (waitingForKey)
            {
                ImGui.Text("Press any key...");
            }
            else
            {
                if (ImGui.Button($"{aimHotkeyName}"))
                {
                    waitingForKey = true; // Seçim modu aktif
                }
            }


            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Show Fov", ref useAimFov);
            if (useAimFov)
            {
                ImGui.SetCursorPosX(10);
                ImGui.SliderFloat("AimFov", ref FOV, 0.0f, 1000.0f, "%.1f");

            }
            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Aimbot Team", ref aimOnTeam);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Aimbot Visiblity", ref aimOnlyOnSpotted);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Trigger Bot", ref triggerbot);
        }

        private void AimbotTab()
        {
            ImGui.GetStyle().FramePadding = new Vector2(4, 4);




            ImGui.Spacing();

            ImGui.SeparatorText("");
            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Esp Snap", ref drawLine);

            if (drawLine)
            {
                ImGui.SetCursorPosX(10);
                ImGui.SliderFloat("Snapline PosY", ref snaplinePos, 0f, 1100f);
            }

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Esp Box", ref box);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Esp Fillbox", ref EspFillBox);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Esp Health", ref EnableHealth);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Esp Bones", ref enableBones);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Esp Name", ref enableName1);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Esp Distance", ref enableDistance);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Esp Weapon", ref weaponEsp);

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Glow Hack", ref glowesp);


        }

        private void triggerLegit()
        {
            ImGui.Spacing();

            ImGui.SeparatorText("");
            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Fov Changer", ref enableFovChanger);
            if (enableFovChanger)
            {
                ImGui.SliderInt("Value", ref FovChanger, 50, 200);
            }

            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("No Recoil", ref rcs);

            if (rcs)
            {
                ImGui.SetCursorPosX(10);
                ImGui.SliderFloat("Recoil Strength", ref rcsStrength, 0f, 2f);
            }


            ImGui.SetCursorPosX(10);
            ImGui.Checkbox("Skin Changer", ref skinchanger);

        }


        private void VisualFovLegit()
        {

            ImGui.Spacing();


            //===================Snaplines Color=========================\\


            ImGui.SeparatorText("");
            ImGui.SetCursorPosX(10);
            ImGui.Text("Snapline Color");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##enemycolor", ref enemyColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);



            //===================Box Color=========================\\

            ImGui.SetCursorPosX(10);
            ImGui.Text("Box Color");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##enemycolor", ref BoxColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);



            //===================Fillbox Color=========================\\


            ImGui.SetCursorPosX(10);
            ImGui.Text("Fill Color");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##fillcolor", ref fillColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);


            //===================Bone Color=========================\\



            ImGui.SetCursorPosX(10);
            ImGui.Text("Bone Color");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##bonecolor", ref BoneColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);



            //===================Name Color=========================\\


            ImGui.SetCursorPosX(10);
            ImGui.Text("Name Color");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##namecolor", ref nameColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);



            //===================Team Color=========================\\


            ImGui.SetCursorPosX(10);
            ImGui.Text("Team Color");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##teamcolor", ref teamColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);



            //===================Fov Color=========================\\


            ImGui.SetCursorPosX(10);
            ImGui.Text("Fov Color");
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(6, 6));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3.0f);

            ImGui.SetCursorPosX(10);
            ImGui.ColorEdit4("##fovcolor", ref circleColor,
                ImGuiColorEditFlags.NoInputs |
                ImGuiColorEditFlags.NoLabel |
                ImGuiColorEditFlags.AlphaPreviewHalf);
            ImGui.PopStyleVar(2);
        }

        private void VisualSnaplineLegit()
        {
            ImGui.Spacing();
            ImGui.SeparatorText("");
            ImGui.SetCursorPosX(10);




            if (hideMenuWaitingForKey)
            {
                ImGui.Text("...");
            }
            else
            {
                if (ImGui.Button($"{HideMenuHotkeyName}", new Vector2(60, 25)))
                {
                    hideMenuWaitingForKey = true;
                }

                ImGui.SameLine(); // Bir sonraki öğeyi aynı satıra koyar
                ImGui.AlignTextToFramePadding();
                ImGui.Text("Hide Menu Key"); // Butonun yanına yazı
            }
        }

        private void MiscTab()
        {

        }




        private void DrawBox(Entity entity)
        {
            float entityHeight = entity.position2d.Y - entity.viewPosition2D.Y;
            Vector2 rectTop = new Vector2(entity.viewPosition2D.X - entityHeight / 4, entity.viewPosition2D.Y);
            Vector2 rectBottom = new Vector2(entity.viewPosition2D.X + entityHeight / 4, entity.viewPosition2D.Y + entityHeight);

            Vector4 boxColor = localPlayer.team == entity.team ? teamColor : BoxColor;
            if (enableVisibilityCheck && localPlayer.team != entity.team)
                boxColor = entity.spotted ? boxColor : hiddenColor;

            drawList.AddRect(rectTop, rectBottom, ImGui.ColorConvertFloat4ToU32(boxColor));

            if (!enableBones)
            {
                Vector2 circleCenter = new Vector2((rectTop.X + rectBottom.X) / 2, rectTop.Y);
                float circleRadius = entityHeight / 8.5f;
            }
        }

        private void DrawFillBox(Entity entity)
        {
            // SAME math as DrawBox
            float entityHeight = entity.position2d.Y - entity.viewPosition2D.Y;

            Vector2 rectTop = new Vector2(
                entity.viewPosition2D.X - entityHeight / 4,
                entity.viewPosition2D.Y
            );

            Vector2 rectBottom = new Vector2(
                entity.viewPosition2D.X + entityHeight / 4,
                entity.viewPosition2D.Y + entityHeight
            );

            // optional: biraz şeffaf yap
            uint fillCol = ImGui.ColorConvertFloat4ToU32(fillColor);

            drawList.AddRectFilled(rectTop, rectBottom, fillCol);
        }


        private void DrawHeadLine(Entity entity)
        {
            Vector4 lineColor =
                localPlayer.team == entity.team ? teamColor : enemyColor;

            // Snapline başlangıcı
            Vector2 lineStart = new Vector2(
                screeenSize.X / 2f,
                screeenSize.Y - snaplinePos
            );

            // 0 = ayak, 1 = kafa
            float t = snaplinePos / screeenSize.Y;
            t = Math.Clamp(t, 0f, 1f);

            Vector2 footPos = entity.position2d;
            Vector2 headPos = entity.viewPosition2D;

            // Dinamik bitiş noktası
            Vector2 endPos = Vector2.Lerp(footPos, headPos, t);

            drawList.AddLine(
                lineStart,
                endPos,
                ImGui.ColorConvertFloat4ToU32(lineColor),
                1.5f
            );
        }


        private void DrawHealthBar(Entity entity)
        {
            if (EnableHealth)
            {
                float entityHeight = entity.position2d.Y - entity.viewPosition2D.Y;
                float boxLeft = entity.viewPosition2D.X - entityHeight / 4 + 0.01f;
                float boxRight = entity.viewPosition2D.X + entityHeight / 4 + 0.01f;

                float barPercentWidth = 0.05f;
                float barHeight = entityHeight * (entity.health / 100f);
                float barPixelWidth = barPercentWidth * (boxRight - boxLeft);

                Vector2 barTop = new Vector2(boxLeft - barPixelWidth, entity.position2d.Y - barHeight);
                Vector2 barBottom = new Vector2(boxLeft, entity.position2d.Y);

                drawList.AddRectFilled(barTop, barBottom, ImGui.ColorConvertFloat4ToU32(barColor));
            }
        }

        private void DrawNameAndWeapon(Entity entity)
        {
            if (weaponEsp)
            {
                Vector2 textLocation2 = new Vector2(entity.viewPosition2D.X, entity.position2d.Y);
                drawList.AddText(textLocation2, ImGui.ColorConvertFloat4ToU32(nameColor), $"GUN : {entity.currentWeaponName}");
            }
            ImGui.SetWindowFontScale(1.0f);
        }

        private void DrawName(Entity entity, int yOffset)
        {
            if (entity == null || string.IsNullOrEmpty(entity.name))
                return;

            if (!enableName1)
                return;

            // Yazıyı ortala
            var textSize = ImGui.CalcTextSize(entity.name);
            float centeredX = entity.viewPosition2D.X - (textSize.X / 2);

            // Kafanın ÜSTÜNE al (sabit + offset)
            float nameY = entity.viewPosition2D.Y - yOffset - 10.0f;

            Vector2 textLocation = new Vector2(centeredX, nameY);

            drawList.AddText(
                textLocation,
                ImGui.ColorConvertFloat4ToU32(nameColor),
                entity.name
            );
        }


        private void DrawDistance(Entity entity)
        {
            if (entity == null)
                return;

            if (!enableDistance)
                return;

            int distanceMeter = (int)(entity.distance / 100.0f);
            string distanceText = $"{distanceMeter}m";

            var textSize = ImGui.CalcTextSize(distanceText);
            float centeredX = entity.position2d.X - (textSize.X / 2);
            float footY = entity.position2d.Y + 5.0f; // ayağın biraz altı

            Vector2 textLocation = new Vector2(centeredX, footY);

            drawList.AddText(
                textLocation,
                ImGui.ColorConvertFloat4ToU32(distanceColor),
                distanceText
            );
        }

      


        private void ScopedCheck(Entity entity)
        {
            Vector2 textLocation = new Vector2(entity.viewPosition2D.X, entity.position2d.Y + yOffset);
            if (entity.scoped)
                drawList.AddText(textLocation, ImGui.ColorConvertFloat4ToU32(nameColor), $"SCOPPED");
        }

        private void DrawBones(Entity entity)
        {
            uint uintColor = ImGui.ColorConvertFloat4ToU32(BoneColor);
            float currentBoneThickness = localPlayer.scoped ? boneThickness : boneThickness / entity.distance;

            drawList.AddLine(entity.bones2d[1], entity.bones2d[2], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[1], entity.bones2d[3], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[1], entity.bones2d[6], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[3], entity.bones2d[4], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[6], entity.bones2d[7], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[4], entity.bones2d[5], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[7], entity.bones2d[8], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[1], entity.bones2d[0], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[0], entity.bones2d[9], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[0], entity.bones2d[11], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[9], entity.bones2d[10], uintColor, currentBoneThickness);
            drawList.AddLine(entity.bones2d[11], entity.bones2d[12], uintColor, currentBoneThickness);
        }

        public void UpdateEntities(IEnumerable<Entity> newEntities)
        {
            entities = new ConcurrentQueue<Entity>(newEntities);
        }

        public void UpdateLocalPlayer(Entity newEntity)
        {
            lock (entityLock)
            {
                localPlayer = newEntity;
            }
        }

        public Entity GetLocalPlayer()
        {
            lock (entityLock)
            {
                return localPlayer;
            }
        }



        void DrawOverlay(Vector2 screenSize)
        {
            ImGui.SetNextWindowSize(screenSize);
            ImGui.SetNextWindowPos(new Vector2(0, 0));
            ImGui.Begin("overlay", ImGuiWindowFlags.NoDecoration
                | ImGuiWindowFlags.NoBackground
                | ImGuiWindowFlags.NoBringToFrontOnFocus
                | ImGuiWindowFlags.NoMove
                | ImGuiWindowFlags.NoInputs
                | ImGuiWindowFlags.NoCollapse
                | ImGuiWindowFlags.NoScrollbar
                | ImGuiWindowFlags.NoScrollWithMouse
                );
        }
    }
}
