using cs;
using Cs;
using Swed64;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Threading;

// ---------- INIT ----------
Swed swed = new Swed("cs2");

IntPtr client = swed.GetModuleBase("client.dll");

// Renderer (ESP) başlat
Renderer renderer = new Renderer();
Thread renderThread = new Thread(new ThreadStart(() => renderer.Start().Wait()));
renderThread.Start();

Vector2 screenSize = renderer.screeenSize;

// Entity listesi ve local player nesnesi
List<Entity> entities = new List<Entity>();
Entity localPlayer = new Entity();

// Hotkey (sol tık)
const int HOTKEY = 0x01;



// Offsets (2.txt de tanımlı olanları aldım; senin projende Offsets sınıfı varsa onu kullanabilirsin)
int dwEntityList = 0x1D13CE8; 
int dwLocalPlayerPawn = 0x1BEEF28;
int dwViewMatrix = 0x1E323D0;

// client_dll.cs Offsets
int m_vOldOrigin = 0x15A0;
int m_iTeamNum = 0x3EB;
int m_lifeState = 0x354;
int m_hPlayerPawn = 0x8FC;
int m_vecViewOffset = 0xD80;

int m_iHealth = 0x34C;
int m_iszPlayerName = 0x6E8;

int m_entitySpottedState = 0x2700;
int m_bSpotted = 0x8;
int m_bOldIsScoped = 0x275C;

int m_modelState = 0x190;
int m_pGameSceneNode = 0x330;

int m_pClippingWeapon = 0x3DE0;
int m_iItemDefinitionIndex = 0x1BA;
int m_AttributeManager = 0x1438;
int m_Item = 0x50;

// client.dll.cs  fov
int m_pCameraServices = 0x1428;
int m_iFOV = 0x288;
int m_bIsScoped = 0x2718;

// glow hack
int m_glowColorOverride = 0x40;
int m_bGlowing = 0x51;
int m_Glow = 0xCB0;

long lastSkinTick = 0;


// ---------- ANA DÖNGÜ ----------
while (true)
{
    entities.Clear();

    // entity list pointer
    IntPtr entityList = swed.ReadPointer(client, dwEntityList);
    IntPtr listEntry = swed.ReadPointer(entityList, 0x10);

    // local player pawn address & temel veriler
    IntPtr localPlayerPawn = swed.ReadPointer(client, dwLocalPlayerPawn);

    localPlayer.pawnAddress = localPlayerPawn;
    localPlayer.team = swed.ReadInt(localPlayerPawn, m_iTeamNum);
    localPlayer.origin = swed.ReadVec(localPlayerPawn, m_vOldOrigin);
    localPlayer.view = swed.ReadVec(localPlayerPawn, m_vecViewOffset);
    localPlayer.position = localPlayer.origin;

    // loop through possible controllers (1..63)
    for (int i = 1; i < 64; i++)
    {
        if (listEntry == IntPtr.Zero) continue;

        IntPtr currentController = swed.ReadPointer(listEntry, i * 112);
        if (currentController == IntPtr.Zero) continue;

        IntPtr controllerAddress = currentController;

        int pawnHandle = swed.ReadInt(currentController, m_hPlayerPawn);
        if (pawnHandle == 0) continue;

        IntPtr listEntry2 = swed.ReadPointer(entityList, 0x8 * ((pawnHandle & 0x7FFF) >> 9) + 0x10);
        IntPtr currentPawn = swed.ReadPointer(listEntry2, 112 * (pawnHandle & 0x1FF));
        if (currentPawn == localPlayer.pawnAddress) continue;

        int lifeState = swed.ReadInt(currentPawn, m_lifeState);
        if (lifeState != 256) continue;

        // takım kontrolü (aimOnTeam) --- EKLEDİM
        int team = swed.ReadInt(currentPawn, m_iTeamNum);
        if (team == localPlayer.team && !renderer.aimOnTeam)
            continue;

        if (renderer.glowesp)
        {
            // sadece enemy glow istiyorsan
            if (team != localPlayer.team)
            {
                swed.WriteInt(
                    currentPawn,
                    m_Glow + m_glowColorOverride,
                    unchecked((int)0xFFFFD700) // GOLD color
                );

                swed.WriteBool(
                    currentPawn,
                    m_Glow + m_bGlowing,
                    true
                );
            }
        }


   

        // scene node / bone matrix
        IntPtr sceneNode = swed.ReadPointer(currentPawn, Offsets.m_pGameSceneNode);


        // get bone array / bone matrix
        IntPtr boneMatrix = swed.ReadPointer(sceneNode, Offsets.m_modelState + 0x80); // 0x80 is the dwBoneMatrix Offset

        float[] viewMatrix1 = swed.ReadMatrix(client + dwViewMatrix);

        IntPtr currentWeapon = swed.ReadPointer(currentPawn, m_pClippingWeapon);
        short weaponDefIndex = 0;
        try
        {
            weaponDefIndex = swed.ReadShort(currentWeapon, m_AttributeManager + m_Item + m_iItemDefinitionIndex);
        }
        catch { }

        // read attributes
        bool spotted = swed.ReadBool(currentPawn, m_entitySpottedState + m_bSpotted);
        bool scoped = swed.ReadBool(currentPawn, m_bOldIsScoped);
        string name = swed.ReadString(currentController, m_iszPlayerName, 16).Split("\0")[0];
        int health = swed.ReadInt(currentPawn, m_iHealth);

        Vector3 origin = swed.ReadVec(currentPawn, m_vOldOrigin);
        Vector3 viewOffset = swed.ReadVec(currentPawn, m_vecViewOffset);

        // build entity
        Entity entity = new Entity();
        entity.pawnAddress = currentPawn;
        entity.controllerAddress = controllerAddress;
        entity.spotted = spotted;
        entity.scoped = scoped;
        entity.name = name;
        entity.team = team;
        entity.health = health;
        entity.origin = origin;
        entity.view = viewOffset;
        entity.position = origin;
        entity.viewOffset = viewOffset;
        entity.distance = Vector3.Distance(entity.origin, localPlayer.origin);
        entity.head = swed.ReadVec(boneMatrix, 6 * 32); // 6 = bone id, 32 = step between bone coordinates.

        ViewMatrix viewMatrix = ReadMatrix(client + Offsets.dwViewMatrix);
        // get head
        entity.head2D = Calculate.WorldToScreen(viewMatrix, entity.head, (int)screenSize.X, (int)screenSize.Y);
        // get distance from crosshair
        entity.pixelDistance = Vector2.Distance(entity.head2D, new Vector2(screenSize.X / 2, screenSize.Y / 2));

        // ================= TRIGGERBOT =================
        if (renderer.triggerbot && WinAPI.GetAsyncKeyState(renderer.triggerKey) < 0)
        {
            if (entities.Count > 0)
            {
                Entity target = entities[0];

                // takım kontrolü
                int targetTeam = swed.ReadInt(target.pawnAddress + Offsets.m_iTeamNum);
                bool isTeammate = (targetTeam == localPlayer.team);

                // teammate ise ve kapalıysa → trigger iptal
                if (!isTeammate || renderer.triggerTeamCheck)
                {
                    bool canShoot = false;

                    Vector3[] bodyPoints =
                    {
                target.origin + new Vector3(0, 0, 64.5f), // head
                target.origin + new Vector3(0, 0, 52.0f), // chest
                target.origin + new Vector3(0, 0, 40.0f), // stomach
            };

                    ViewMatrix viewMatrix2 = ReadMatrix(client + Offsets.dwViewMatrix);
                    Vector2 screenCenter = new Vector2(screenSize.X / 2, screenSize.Y / 2);

                    foreach (Vector3 point in bodyPoints)
                    {
                        Vector2 point2D = Calculate.WorldToScreen(
                            viewMatrix2,
                            point,
                            (int)screenSize.X,
                            (int)screenSize.Y
                        );

                        if (point2D == Vector2.Zero)
                            continue;

                        float dist = Vector2.Distance(point2D, screenCenter);

                        if (dist <= renderer.FOV)
                        {
                            canShoot = true;
                            break;
                        }
                    }

                    if (canShoot)
                    {
                        if (renderer.burstMode)
                        {
                            for (int shot = 0; shot < renderer.burstShots; shot++)
                            {
                                WinAPI.mouse_event(WinAPI.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
                                Thread.Sleep(20);
                                WinAPI.mouse_event(WinAPI.MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);

                                if (shot < renderer.burstShots - 1)
                                    Thread.Sleep(renderer.burstDelay);
                            }

                            Thread.Sleep(300);
                        }
                        else
                        {
                            Thread.Sleep(renderer.triggerDelay);
                            WinAPI.mouse_event(
                                WinAPI.MOUSEEVENTF_LEFTDOWN | WinAPI.MOUSEEVENTF_LEFTUP,
                                0, 0, 0, 0
                            );
                        }
                    }
                }
            }
        }
        // =================================================


        if (renderer.rcs && GetAsyncKeyState(0x01) < 0)
        {
            Vector3 currentPunch = swed.ReadVec(localPlayer.pawnAddress + Offsets.m_aimPunchAngle);
            Vector3 viewAngles = swed.ReadVec(client + Offsets.dwViewAngles);

            // Calculer la différence de recul
            Vector3 punchDelta = new Vector3(
                (currentPunch.X - renderer.lastPunch.X) * 2.0f,
                (currentPunch.Y - renderer.lastPunch.Y) * 2.0f,
                0
            );

            // Appliquer le smoothing et la force
            float smoothing = 0.85f; // Valeur entre 0 et 1
            Vector3 aimOffset = new Vector3(
                punchDelta.X * renderer.rcsStrength,
                punchDelta.Y * renderer.rcsStrength,
                0
            );

            // Appliquer le smoothing
            aimOffset = new Vector3(
                (aimOffset.X * (1 - smoothing)) + (renderer.lastAimOffset.X * smoothing),
                (aimOffset.Y * (1 - smoothing)) + (renderer.lastAimOffset.Y * smoothing),
                0
            );

            // Calculer les nouveaux angles
            Vector3 newAngles = new Vector3(
                viewAngles.X - aimOffset.X,
                viewAngles.Y - aimOffset.Y,
                0
            );

            // Normaliser les angles
            while (newAngles.Y > 180) newAngles.Y -= 360;
            while (newAngles.Y < -180) newAngles.Y += 360;
            if (newAngles.X > 89) newAngles.X = 89;
            if (newAngles.X < -89) newAngles.X = -89;

            // Appliquer les nouveaux angles
            swed.WriteVec(client + Offsets.dwViewAngles, newAngles);

            // Sauvegarder les valeurs pour le prochain frame
            renderer.lastPunch = currentPunch;
            renderer.lastAimOffset = aimOffset;
        }


        entities.Add(entity);

        if (boneMatrix != IntPtr.Zero)
        {
            try
            {
                entity.bones = Cs.Calculate.ReadBones(boneMatrix, swed);
                entity.bones2d = Cs.Calculate.ReadBones2d(entity.bones, viewMatrix1, renderer.screeenSize);
            }
            catch
            {
                entity.bones = new List<Vector3>();
                entity.bones2d = new List<Vector2>();
            }
        }

        entity.position2d = Cs.Calculate.WordToScreen(viewMatrix1, entity.position, renderer.screeenSize);
        entity.viewPosition2D = Cs.Calculate.WordToScreen(viewMatrix1, Vector3.Add(entity.position, entity.viewOffset), renderer.screeenSize);

        entity.currentWeaponIndex = weaponDefIndex;
        try
        {
            entity.currentWeaponName = Enum.GetName(typeof(Weapon), weaponDefIndex);
        }
        catch
        {
            entity.currentWeaponName = "Unknown";
        }

        entities.Add(entity);

        Console.ForegroundColor = ConsoleColor.Green;
        if (team != localPlayer.team) Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"{entity.health}hp, distance: {(int)(entity.distance) / 100}m, name: {entity.name}, head coordinate: {entity.head}");
        Console.ResetColor();
    }

    // ESP güncelleme
    renderer.UpdateLocalPlayer(localPlayer);
    renderer.UpdateEntities(entities);

    if (renderer.waitingForKey)
    {
        for (int i = 0; i < 256; i++)
        {
            if (GetAsyncKeyState(i) < 0)
            {
                renderer.aimHotkey = i;
                renderer.aimHotkeyName = KeyHelper.GetKeyName(i); // kendi helper'ımızı kullanıyoruz
                renderer.waitingForKey = false;
                break;
            }
        }
    }

    if (renderer.hideMenuWaitingForKey)
    {
        for (int i = 0; i < 256; i++)
        {
            if (GetAsyncKeyState(i) < 0)
            {
                renderer.HideMenuKey = i;
                renderer.HideMenuHotkeyName = KeyHelper.GetKeyName(i); // kendi helper'ımızı kullanıyoruz
                renderer.hideMenuWaitingForKey = false;
                break;
            }
        }
    }


    // En yakın hedefi seç
    // En yakın hedefi seç
    entities = entities.OrderBy(o => o.pixelDistance).ToList();

    if (entities.Count > 0 && GetAsyncKeyState(renderer.aimHotkey) < 0 && renderer.aimbotV2)
    {
        Entity target = entities[0];

        Vector3 playerEye = localPlayer.origin + localPlayer.view;

        if (!renderer.useAimFov || target.pixelDistance < renderer.FOV)
        {
            // BODY → HEAD geçişi
            Vector3 body = target.origin;
            body.Z += 45.0f; // göğüs (oyuna göre 40–55 arası ayarlanır)

            Vector3 aimTarget;

            if (target.pixelDistance < 25.0f) // çok yakınsa
            {
                aimTarget = target.head;
            }
            else
            {
                aimTarget = body;
            }

            Vector2 aimAngles = Calculate.CalculateAngles(playerEye, aimTarget);

            float smooth = 0.4f;

            Vector3 currentAngles = swed.ReadVec(client + Offsets.dwViewAngles);
            Vector3 newAnglesVec3 = new Vector3(
                currentAngles.X + (aimAngles.Y - currentAngles.X) * smooth,
                currentAngles.Y + (aimAngles.X - currentAngles.Y) * smooth,
                0.0f
            );

            swed.WriteVec(client + Offsets.dwViewAngles, newAnglesVec3);
        }

        Thread.Sleep(20);
    }






    if (renderer.enableFovChanger) // Renderer.cs'de public bool enableFovChanger = false; tanımla
    {
        uint desiredFov = (uint)renderer.FovChanger;
        IntPtr cameraServices = swed.ReadPointer(localPlayerPawn, m_pCameraServices);
        if (cameraServices != IntPtr.Zero)
        {
            uint currentFov = swed.ReadUInt(cameraServices + m_iFOV);
            bool isScoped = swed.ReadBool(localPlayerPawn, m_bIsScoped);

            if (!isScoped && currentFov != desiredFov)
            {
                swed.WriteUInt(cameraServices + m_iFOV, desiredFov);
            }
        }
    }

    // HOTKEY kaldırıldı, çünkü artık Renderer’den geliyor

    entities = entities.OrderBy(o => o.pixelDistance).ToList(); // closest

    if (entities.Count > 0 && GetAsyncKeyState(renderer.aimHotkey) < 0 && renderer.aimbot)
    {
        // get view pos
        Vector3 playerView = Vector3.Add(localPlayer.origin, localPlayer.view);
        Vector3 entityView = Vector3.Add(entities[0].origin, entities[0].view);

        // check if in FOV
        if (!renderer.useAimFov || entities[0].pixelDistance < renderer.FOV) // checkbox kapalıysa hep aktif
        {
            Vector2 newAngles = Calculate.CalculateAngles(playerView, entities[0].head);
            Vector3 newAnglesVec3 = new Vector3(newAngles.Y, newAngles.X, 0.0f);

            swed.WriteVec(client, Offsets.dwViewAngles, newAnglesVec3);
        }
    }


    Thread.Sleep(10); // change depending on your need.
}






// hotkey import

[DllImport("user32.dll")]
static extern short GetAsyncKeyState(int vKey);

ViewMatrix ReadMatrix(IntPtr matrixAddress)
{
    var viewMatrix = new ViewMatrix();
    var matrix = swed.ReadMatrix(matrixAddress);

    // convert into our class

    // first row
    viewMatrix.m11 = matrix[0];
    viewMatrix.m12 = matrix[1];
    viewMatrix.m13 = matrix[2];
    viewMatrix.m14 = matrix[3];

    // second
    viewMatrix.m21 = matrix[4];
    viewMatrix.m22 = matrix[5];
    viewMatrix.m23 = matrix[6];
    viewMatrix.m24 = matrix[7];

    // third
    viewMatrix.m31 = matrix[8];
    viewMatrix.m32 = matrix[9];
    viewMatrix.m33 = matrix[10];
    viewMatrix.m34 = matrix[11];

    // fourth
    viewMatrix.m41 = matrix[12];
    viewMatrix.m42 = matrix[13];
    viewMatrix.m43 = matrix[14];
    viewMatrix.m44 = matrix[15];

    return viewMatrix;
}


