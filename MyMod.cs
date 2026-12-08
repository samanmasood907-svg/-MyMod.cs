using System;
using System.IO;
using System.Drawing;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;

public class RoleAndSave : Script
{
    private int menuState = 0; 
    private int selectedIndex = 0;
    private string roleFile = @"scripts\SavedRole.txt";
    private string posFile = @"scripts\LastPosition.txt";
    private bool initialLoadDone = false;
    private int startDelayTimer = 0;
    private int saveTimer = 0;
    private int lastDownPressTime = 0;
    private string currentSavedRole = "";

    private string[] mainOptions = { "1. Police (پۆلیس)", "2. Gang (گەنگ)", "Daxstni Menu (داخستن)" };
    private string[] policeRanks = { "Barewabar", "Jegri Barewabar", "Afsar", "Garanawa" };
    private string[] gangRanks = { "Sarok Gang", "Jegri Gang", "Andami Gang", "Garanawa" };

    public RoleAndSave() { Tick += OnTick; }

    private void OnTick(object sender, EventArgs e)
    {
        Ped player = Game.Player.Character;
        if (player == null || !player.Exists()) return;

        if (startDelayTimer == 0) { startDelayTimer = Game.GameTime + 2000; return; }
        if (Game.GameTime < startDelayTimer) return;

        if (!initialLoadDone)
        {
            initialLoadDone = true;
            if (File.Exists(roleFile))
            {
                string savedData = File.ReadAllText(roleFile).Trim();
                if (!string.IsNullOrEmpty(savedData))
                {
                    currentSavedRole = savedData;
                    ApplyRoleStats(currentSavedRole, false);
                    LoadLastPosition();
                    GTA.UI.Notification.Show("~g~Baxerbeitawa! ~w~Rol w jlakant garayawa.");
                }
            }
            menuState = 1; selectedIndex = 0; return;
        }

        if (!string.IsNullOrEmpty(currentSavedRole) && !player.IsDead)
        {
            if (player.Model.Hash != (int)GetModelForRole(currentSavedRole)) ApplyRoleStats(currentSavedRole, false);
        }

        if (Game.GameTime > saveTimer) { saveTimer = Game.GameTime + 5000; SaveCurrentPosition(); }

        if (menuState == 0)
        {
            if (Game.IsControlJustPressed(Control.PhoneDown))
            {
                if (Game.GameTime - lastDownPressTime < 400) { menuState = 1; selectedIndex = 0; }
                lastDownPressTime = Game.GameTime;
            }
            return;
        }

        Game.DisableControlThisFrame(Control.PhoneUp);
        Game.DisableControlThisFrame(Control.PhoneDown);
        Game.DisableControlThisFrame(Control.Jump);

        string title = menuState == 1 ? "~b~HALBZHARDNI BASH" : (menuState == 2 ? "~b~PLAKANI POLICE" : "~r~PLAKANI GANG");
        string[] currentList = menuState == 1 ? mainOptions : (menuState == 2 ? policeRanks : gangRanks);
        DrawMenu(title, currentList);

        if (Game.IsDisabledControlJustPressed(Control.PhoneDown)) selectedIndex = (selectedIndex + 1) % currentList.Length;
        else if (Game.IsDisabledControlJustPressed(Control.PhoneUp)) selectedIndex = (selectedIndex - 1 + currentList.Length) % currentList.Length;
        if (Game.IsDisabledControlJustPressed(Control.Jump)) HandleSelection();
    }
    private void HandleSelection()
    {
        if (menuState == 1)
        {
            if (selectedIndex == 0) { menuState = 2; selectedIndex = 0; }
            else if (selectedIndex == 1) { menuState = 3; selectedIndex = 0; }
            else if (selectedIndex == 2) menuState = 0;
        }
        else if (menuState == 2)
        {
            if (selectedIndex == 0) SelectAndSave("POLICE_BOSS");
            else if (selectedIndex == 1) SelectAndSave("POLICE_DEPUTY");
            else if (selectedIndex == 2) SelectAndSave("POLICE_OFFICER");
            else if (selectedIndex == 3) { menuState = 1; selectedIndex = 0; }
        }
        else if (menuState == 3)
        {
            if (selectedIndex == 0) SelectAndSave("GANG_BOSS");
            else if (selectedIndex == 1) SelectAndSave("GANG_DEPUTY");
            else if (selectedIndex == 2) SelectAndSave("GANG_MEMBER");
            else if (selectedIndex == 3) { menuState = 1; selectedIndex = 0; }
        }
    }

    private void SelectAndSave(string roleCode)
    {
        try { Directory.CreateDirectory("scripts"); File.WriteAllText(roleFile, roleCode); currentSavedRole = roleCode; ApplyRoleStats(roleCode, true); SaveCurrentPosition(); GTA.UI.Notification.Show("~g~Rol w jlakant Save kran!"); } catch { }
        menuState = 0;
    }

    private PedHash GetModelForRole(string roleCode)
    {
        if (roleCode == "POLICE_BOSS") return PedHash.FibSec01SMM;
        if (roleCode == "POLICE_DEPUTY") return PedHash.Swat01SMY;
        if (roleCode == "POLICE_OFFICER") return PedHash.Cop01SMY;
        if (roleCode == "GANG_BOSS") return PedHash.BallaOrig01GMY;
        if (roleCode == "GANG_DEPUTY") return PedHash.Famca01GMY;
        if (roleCode == "GANG_MEMBER") return PedHash.Vagos01GFY;
        return PedHash.Michael;
    }

    private void ApplyRoleStats(string roleCode, bool teleport)
    {
        Game.Player.ChangeModel(GetModelForRole(roleCode));
        Script.Wait(100);
        Ped p = Game.Player.Character;
        p.SetDefaultClothes();
        p.Weapons.RemoveAll();

        if (roleCode.StartsWith("POLICE"))
        {
            p.Weapons.Give(WeaponHash.CombatPistol, 999, true, true);
            p.Weapons.Give(WeaponHash.StunGun, 1, false, true);
            if (roleCode != "POLICE_OFFICER") { p.Weapons.Give(WeaponHash.CarbineRifle, 999, false, true); p.Armor = 100; }
            if (teleport) p.Position = new Vector3(441.2f, -981.9f, 30.6f);
        }
        else if (roleCode.StartsWith("GANG"))
        {
            p.Weapons.Give(WeaponHash.Pistol, 999, true, true);
            p.Weapons.Give(WeaponHash.Knife, 1, false, true);
            if (roleCode == "GANG_BOSS") { p.Weapons.Give(WeaponHash.AssaultRifle, 999, false, true); p.Armor = 100; }
            if (teleport) p.Position = new Vector3(-14.5f, -1441.2f, 31.1f);
        }
    }

    private void SaveCurrentPosition()
    {
        try { Ped p = Game.Player.Character; if (p == null || !p.Exists() || p.IsDead) return; Directory.CreateDirectory("scripts"); File.WriteAllText(posFile, string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}", p.Position.X, p.Position.Y, p.Position.Z, p.Heading, p.Health, p.Armor)); } catch { }
    }

    private void LoadLastPosition()
    {
        try { Ped p = Game.Player.Character; if (File.Exists(posFile) && p != null && p.Exists()) { string[] pt = File.ReadAllText(posFile).Trim().Split('|'); if (pt.Length >= 6) { p.Position = new Vector3(float.Parse(pt[0], CultureInfo.InvariantCulture), float.Parse(pt[1], CultureInfo.InvariantCulture), float.Parse(pt[2], CultureInfo.InvariantCulture)); p.Heading = float.Parse(pt[3], CultureInfo.InvariantCulture); p.Health = int.Parse(pt[4]); p.Armor = int.Parse(pt[5]); } } } catch { }
    }

    private void DrawMenu(string title, string[] items)
    {
        new GTA.UI.ContainerElement(new PointF(50, 50), new SizeF(430, 60 + (items.Length * 45)), Color.FromArgb(210, 0, 0, 0)).Draw();
        new GTA.UI.TextElement(title, new PointF(65, 60), 0.55f, Color.White).Draw();
        for (int i = 0; i < items.Length; i++) new GTA.UI.TextElement((i == selectedIndex ? "-> " : "   ") + items[i], new PointF(65, 110 + (i * 45)), 0.45f, i == selectedIndex ? Color.Yellow : Color.White).Draw();
    }
}
