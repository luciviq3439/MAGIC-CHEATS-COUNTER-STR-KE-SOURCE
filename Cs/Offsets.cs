using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace cs
{
    public class Offsets
    {
        // offsets.cs
        public static int dwViewAngles = 0x1E3C800;
        public static int dwLocalPlayerPawn = 0x1BEEF28;
        public static int dwEntityList = 0x1D13CE8;
        public static int dwViewMatrix = 0x1E323D0;

        //client.dll.cs
        public static int m_hPlayerPawn = 0x8FC;
        public static int m_iHealth = 0x34C;
        public static int m_vOldOrigin = 0x15A0;
        public static int m_iTeamNum = 0x3EB;
        public static int m_vecViewOffset = 0xD80;
        public static int m_lifeState = 0x354;
        public static int m_entitySpottedState1 = 0x2700;
        public static int m_bSpotted1 = 0x8;
        public static int m_modelState = 0x190;
        public static int m_pGameSceneNode = 0x330;
        public static int m_aimPunchAngle = 0x16E4;

        public static int m_iItemIDHigh = 0x1D0;
        public static int m_nFallbackPaintKit = 0x1870;
        public static int m_flFallbackWear = 0x1878;
        public static int m_AttributeManager = 0x1390;
        public static int m_Item = 0x50;
        public static int m_hMyWeapons = 0x40;
        public static int m_pWeaponServices = 0x13F0;
    }
}