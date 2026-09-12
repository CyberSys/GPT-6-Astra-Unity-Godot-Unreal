using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astra
{
    public class GameUI : MonoBehaviour
    {
        public bool InventoryOpen, PauseOpen, WelcomeOpen, DirectorOpen, ConsoleOpen, ModesOpen, DebugOpen, RecipesOpen;
        public bool AnyOpen => InventoryOpen || PauseOpen || WelcomeOpen || DirectorOpen || ConsoleOpen || ModesOpen;
        public string Station = "";
        public Vector3Int StationPosition;
        public string Search = "", MobSearch = "";
        public string Category = "All";
        public ItemStack Carried = new ItemStack();
        public ItemStack[] CraftGrid = Enumerable.Range(0,9).Select(_ => new ItemStack()).ToArray();
        readonly string[] categories = { "All", "Building", "Colored", "Natural", "Functional", "Redstone", "Tools", "Combat", "Food", "Ingredients", "Spawn Eggs", "Player Inventory" };
        readonly List<string> history = new List<string>();
        readonly List<(string text, float until)> notices = new List<(string,float)>();
        GUIStyle text, small, title, button, field, centered, number;
        Texture2D pixel, heart, food, shield, bubble, cross;
        string tooltip, command = "", recipeSearch = "";
        Vector2 scroll, mobScroll, recipeScroll;
        float fps;
        ItemDef inspected;
        bool focusSearch, focusConsole, searchFocused, clearFocus;
        Game G => Game.I;
        float Scale => Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        Vector2 MouseGUI => Event.current.mousePosition;
        static readonly Color Ink = new Color(.085f,.09f,.105f,.98f), PanelColor = new Color(.19f,.205f,.23f,.98f), SlotColor = new Color(.115f,.125f,.145f), Border = new Color(.40f,.43f,.46f), Accent = new Color(.56f,.79f,.37f), Muted = new Color(.65f,.70f,.74f);

        public void Notify(string message)
        {
            notices.Add((message, Time.unscaledTime + 5)); if (notices.Count > 5) notices.RemoveAt(0);
            history.Add(message); if (history.Count > 40) history.RemoveAt(0);
        }
        public void HandleInput()
        {
            if (G.IsTestRun && !G.TestInputEnabled) return;
            var k = G.IsTestRun ? G.TestKeyboard : Keyboard.current; if (k == null) return;
            if (k.escapeKey.wasPressedThisFrame)
            {
                if (AnyOpen) CloseAll(); else PauseOpen = true;
                return;
            }
            if (k.f3Key.wasPressedThisFrame) DebugOpen = !DebugOpen;
            if (k.f4Key.wasPressedThisFrame) { CloseAll(); ModesOpen = true; }
            if (k.f8Key.wasPressedThisFrame) { bool was = DirectorOpen; CloseAll(); DirectorOpen = !was; }
            if (k.f2Key.wasPressedThisFrame)
            {
                string path = Path.Combine(Application.persistentDataPath, "Screenshots", DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                Directory.CreateDirectory(Path.GetDirectoryName(path)); ScreenCapture.CaptureScreenshot(path); Notify("Screenshot: " + path);
            }
            if (!PauseOpen && !WelcomeOpen && !ModesOpen && !DirectorOpen && !ConsoleOpen && k.eKey.wasPressedThisFrame)
            {
                bool editing = searchFocused && InventoryOpen;
                if (!editing) { if (InventoryOpen) CloseAll(); else { InventoryOpen = true; Search = ""; focusSearch = false; } }
            }
            if (!AnyOpen && (k.tKey.wasPressedThisFrame || k.slashKey.wasPressedThisFrame))
            { ConsoleOpen = true; focusConsole = true; command = k.slashKey.wasPressedThisFrame ? "/" : ""; }
        }
        public void CloseAll()
        {
            ReturnCraftGrid();
            InventoryOpen = PauseOpen = WelcomeOpen = DirectorOpen = ConsoleOpen = ModesOpen = false;
            Station = ""; clearFocus = true; searchFocused = false;
        }
        void ReturnCraftGrid()
        {
            if (G?.Player == null) return;
            foreach (var s in CraftGrid) if (!s.Empty) { int left = G.Player.Inventory.Add(s); if (left > 0) G.Drop(new ItemStack(s.id,left) { durability = s.durability, enchant = s.enchant }, G.Player.transform.position + Vector3.up); s.Clear(); }
            if (!Carried.Empty) { int left = G.Player.Inventory.Add(Carried); if (left > 0) G.Drop(new ItemStack(Carried.id,left), G.Player.transform.position + Vector3.up); Carried.Clear(); }
        }
        public void OpenStation(string station, Vector3Int p)
        {
            CloseAll(); Station = station; StationPosition = p; InventoryOpen = true; Category = "Player Inventory";
        }
        void InitStyles()
        {
            if (text != null) return;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 20, normal = { textColor = new Color(.93f,.94f,.92f) }, clipping = TextClipping.Clip };
            small = new GUIStyle(text) { fontSize = 15, normal = { textColor = Muted }, wordWrap = true };
            title = new GUIStyle(text) { fontSize = 32, fontStyle = FontStyle.Bold };
            centered = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
            number = new GUIStyle(text) { alignment = TextAnchor.LowerRight, fontSize = 17, fontStyle = FontStyle.Bold };
            button = new GUIStyle(centered) { fontSize = 17, hover = { textColor = Color.white }, active = { textColor = Accent } };
            field = new GUIStyle(text) { fontSize = 19, padding = new RectOffset(12,8,7,3), normal = { textColor = Color.white, background = Texture2D.blackTexture } };
            pixel = Texture2D.whiteTexture;
            heart = Mask(new[] {"00000000","01100110","11111111","11111111","01111110","00111100","00011000","00000000"});
            food = Mask(new[] {"00001100","00011110","00111110","01111100","01111000","00110000","01000000","10000000"});
            shield = Mask(new[] {"11111111","11111111","11111111","11111111","01111110","01111110","00111100","00011000"});
            bubble = Mask(new[] {"00111100","01000010","10001001","10000101","10000001","10000001","01000010","00111100"});
            cross = Mask(new[] {"0001000","0001000","0001000","1111111","0001000","0001000","0001000"});
        }
        Texture2D Mask(string[] rows)
        {
            var tex = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y=0;y<rows.Length;y++) for(int x=0;x<rows[y].Length;x++) tex.SetPixel(x,rows.Length-y-1, rows[y][x]=='1' ? Color.white : Color.clear);
            tex.Apply(); return tex;
        }
        void OnGUI()
        {
            InitStyles(); var oldMatrix = GUI.matrix; float scale = Scale;
            if (clearFocus) { GUI.FocusControl(null); clearFocus = false; }
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600 * scale) * .5f,(Screen.height - 900 * scale) * .5f,0),Quaternion.identity,Vector3.one * scale);
            tooltip = "";
            if (G != null && G.IsTestRun && (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseUp || Event.current.type == EventType.KeyDown || Event.current.type == EventType.KeyUp || Event.current.type == EventType.ScrollWheel)) Event.current.Use();
            if (G == null || !G.Initialized)
            {
                Fill(new Rect(0,0,1600,900), Ink); Label(new Rect(0,320,1600,65), "BLOCKLANDS", new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = 48 });
                Label(new Rect(0,398,1600,40), G?.LoadingText ?? "Starting...", centered);
                Fill(new Rect(590,465,420,5), Border); Fill(new Rect(590,465,150 + Mathf.PingPong(Time.realtimeSinceStartup*65,260),5), Accent);
                GUI.matrix = oldMatrix; return;
            }
            fps = Mathf.Lerp(fps, 1 / Mathf.Max(.0001f,Time.unscaledDeltaTime), .015f);
            DrawHUD();
            if (G.Player.Health <= 0) DrawDeath();
            else if (WelcomeOpen) DrawWelcome();
            else if (PauseOpen) DrawPause();
            else if (ModesOpen) DrawModes();
            else if (DirectorOpen) DrawDirector();
            else if (InventoryOpen)
            {
                Dim();
                if (G.Creative && string.IsNullOrEmpty(Station) && Category != "Player Inventory") DrawCreative();
                else DrawInventory();
            }
            else if (ConsoleOpen) DrawConsole();
            if (!Carried.Empty && InventoryOpen) DrawItem(new Rect(MouseGUI.x-22,MouseGUI.y-22,44,44),Carried);
            if (!string.IsNullOrEmpty(tooltip) && Carried.Empty)
            {
                Vector2 m = MouseGUI; float w = Mathf.Min(410,Mathf.Max(150,text.CalcSize(new GUIContent(tooltip)).x + 25));
                Rect r = new Rect(Mathf.Min(m.x+18,1580-w),Mathf.Min(m.y+18,840),w,54); Panel(r, new Color(.12f,.08f,.18f,.98f)); Label(new Rect(r.x+10,r.y+8,r.width-20,40),tooltip,small);
            }
            searchFocused = GUI.GetNameOfFocusedControl() == "creative_search";
            GUI.matrix = oldMatrix;
        }
        void DrawHUD()
        {
            var p = G.Player; float hotX = 800 - 9*27;
            if (!AnyOpen) GUI.DrawTexture(new Rect(790,440,20,20),cross);
            Panel(new Rect(hotX-5,824,496,65),new Color(.10f,.105f,.115f,.83f));
            for (int i=0;i<9;i++)
            {
                Rect r=new Rect(hotX+i*54,830,50,50); DrawSlot(r,i==p.Selected); DrawItem(r,p.Inventory.Slots[i]);
                Label(new Rect(r.x+4,r.y+2,14,15),(i+1).ToString(),new GUIStyle(small){fontSize=10});
            }
            if (!p.Held.Empty) Label(new Rect(450,793,700,27),Catalog.Item(p.Held.id)?.Name ?? p.Held.id,centered);
            if (!G.Creative)
            {
                for (int i=0;i<10;i++)
                {
                    TintIcon(new Rect(hotX+i*23,765,21,21),heart,new Color(.18f,.08f,.09f));
                    if(p.Health>i*2) TintIcon(new Rect(hotX+i*23,765,21,21),heart,p.Health>=i*2+2?new Color(.91f,.20f,.22f):new Color(.60f,.18f,.20f));
                    TintIcon(new Rect(hotX+264+i*23,765,21,21),food,p.Hunger>i*2?new Color(.79f,.47f,.22f):new Color(.18f,.13f,.10f));
                    if(p.ArmorPoints>0) TintIcon(new Rect(hotX+i*23,739,21,21),shield,p.ArmorPoints>i*2?new Color(.73f,.82f,.89f):new Color(.18f,.20f,.24f));
                    if(p.Underwater) TintIcon(new Rect(hotX+264+i*23,739,21,21),bubble,p.Oxygen>i*2?new Color(.45f,.75f,1):new Color(.10f,.19f,.26f));
                }
                Fill(new Rect(hotX,819,486,4),new Color(.08f,.11f,.06f));
                float baseXP = p.Level*p.Level*7, nextXP=(p.Level+1)*(p.Level+1)*7;
                Fill(new Rect(hotX,819,486*(p.XP-baseXP)/(nextXP-baseXP),4),Accent);
                Label(new Rect(762,740,76,26),p.Level.ToString(),new GUIStyle(centered){normal={textColor=Accent}});
            }
            if (p.MiningProgress>0 && !AnyOpen)
            {
                Fill(new Rect(750,485,100,5),Ink); Fill(new Rect(750,485,100*Mathf.Clamp01(p.MiningProgress),5),Accent);
            }
            int bar=0;
            foreach(var mob in G.Mobs.Entities)
            {
                if(mob==null || !mob.Def.Boss || mob.Health<=0 || Vector3.Distance(mob.transform.position,p.transform.position)>150) continue;
                Label(new Rect(500,25+bar*54,600,24),mob.Def.Name,centered);
                Fill(new Rect(545,54+bar*54,510,10),Ink); Fill(new Rect(548,57+bar*54,504*Mathf.Clamp01(mob.Health/mob.Def.Health),4),new Color(.77f,.28f,.80f)); bar++; if(bar==3)break;
            }
            if(DebugOpen)
            {
                Panel(new Rect(18,18,390,207),new Color(.04f,.06f,.08f,.8f));
                string info=$"Astra Blocklands / Unity 6.6\n{fps:F0} FPS | {G.World.LoadedChunks} chunks | queue {G.World.PendingChunks}\nXYZ {p.transform.position.x:F2} / {p.transform.position.y:F2} / {p.transform.position.z:F2}\n{G.World.Dimension} / {G.World.BiomeAt((int)p.transform.position.x,(int)p.transform.position.z)}\nSeed {G.World.Seed} | {(G.Creative?"Creative":"Survival")}\nEntities {G.Mobs.Entities.Count} | items {G.Drops.Count}\nTime {G.DayTime:F3} | HP {p.Health:F1} | Food {p.Hunger:F1}";
                Label(new Rect(30,28,365,186),info,new GUIStyle(small){fontSize=17});
            }
            if(!AnyOpen && !DebugOpen) Label(new Rect(22,20,520,25),"BLOCKLANDS  /  "+G.World.Dimension.ToString().ToUpperInvariant(),new GUIStyle(small){fontSize=13});
            if(!AnyOpen) Label(new Rect(22,861,430,22),"E  Inventory     F4  Mode     F8  Director     T  Chat",small);
            for(int i=notices.Count-1;i>=0;i--) if(notices[i].until<Time.unscaledTime) notices.RemoveAt(i);
            if(!AnyOpen && notices.Count>0)
            {
                var notice=notices[notices.Count-1]; Label(new Rect(360,692,880,45),notice.text,new GUIStyle(centered){fontSize=17,wordWrap=true});
            }
            if(p.FireTime>0) { Fill(new Rect(0,880,1600,20),new Color(1,.35f,.02f,.55f)); Fill(new Rect(0,0,12,900),new Color(1,.2f,0,.24f)); }
        }
        void DrawCreative()
        {
            Rect panel=new Rect(225,91,1150,678); Panel(panel,PanelColor);
            Label(new Rect(254,110,620,43),"CREATIVE INVENTORY",title);
            Label(new Rect(254,155,690,23),$"{Catalog.Items.Count} items  /  {G.Mobs.Definitions.Count} creatures  /  unlimited possibilities",small);
            if(Button(new Rect(1304,108,44,35),"X"))CloseAll();
            for(int i=0;i<categories.Length;i++)
                if(Button(new Rect(245,196+i*41,174,36),categories[i],Category==categories[i])) {Category=categories[i];scroll=Vector2.zero;}
            Label(new Rect(438,193,64,30),"Find",small);
            GUI.SetNextControlName("creative_search"); Search=GUI.TextField(new Rect(490,189,603,38),Search,field);
            if(focusSearch){GUI.FocusControl("creative_search");focusSearch=false;}
            if(Button(new Rect(1101,189,245,38),"Clear selected slot")){G.Player.Held.Clear();G.Player.RefreshHeld();}
            var items=Catalog.Items.Where(x=>!string.IsNullOrEmpty(x.Key) && (Category=="All" || x.Category==Category) && (string.IsNullOrWhiteSpace(Search) || x.Name.IndexOf(Search,StringComparison.OrdinalIgnoreCase)>=0 || x.Key.IndexOf(Search,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
            Rect viewport=new Rect(438,241,666,407); int cols=10; int rows=Mathf.CeilToInt(items.Count/(float)cols);
            scroll=GUI.BeginScrollView(viewport,scroll,new Rect(0,0,640,Mathf.Max(407,rows*62)),false,true);
            for(int i=0;i<items.Count;i++)
            {
                float y=i/cols*62; if(y+60<scroll.y || y>scroll.y+407)continue;
                var r=new Rect(i%cols*63,y,58,58); DrawSlot(r,false); DrawIcon(new Rect(r.x+6,r.y+5,46,46),items[i].Key);
                if(r.Contains(Event.current.mousePosition))
                {
                    tooltip=items[i].Name; inspected=items[i];
                    if(Event.current.type==EventType.MouseDown && Event.current.button<=1)
                    {
                        G.Player.Inventory.Slots[G.Player.Selected]=new ItemStack(items[i].Key,Event.current.button==1?Math.Max(1,items[i].MaxStack):1);
                        G.Player.RefreshHeld(); Event.current.Use();
                    }
                }
            }
            GUI.EndScrollView();
            Panel(new Rect(1121,241,227,407),Ink);
            var shown=inspected??Catalog.Item(G.Player.Held.id);
            if(shown!=null)
            {
                DrawIcon(new Rect(1184,270,104,104),shown.Key);
                Label(new Rect(1136,396,198,64),shown.Name,new GUIStyle(centered){wordWrap=true,fontSize=21});
                Label(new Rect(1138,471,190,111),$"{shown.Category}\n\nLeft click: select item\nRight click: full stack\n1–9: hotbar slot",small);
            }
            Label(new Rect(440,661,670,26),$"{items.Count} results   •   Click an item, then close with E or Esc",small);
            DrawInventorySlots(G.Player.Inventory,new Vector2(440,697),9,9,54);
            if(Button(new Rect(1121,699,226,45),"Player inventory"))Category="Player Inventory";
        }
        void DrawInventory()
        {
            var inv=G.Player.Inventory; Rect panel=new Rect(310,103,980,660);Panel(panel,PanelColor);
            string heading=string.IsNullOrEmpty(Station)?"INVENTORY":(Catalog.Item(Station)?.Name??Station.Replace('_',' ')).ToUpperInvariant();
            Label(new Rect(338,125,690,43),heading,title);
            if(Button(new Rect(1220,120,44,35),"X"))CloseAll();
            if(G.Creative && string.IsNullOrEmpty(Station) && Button(new Rect(1070,123,130,34),"Catalog"))Category="All";
            if(string.IsNullOrEmpty(Station) || Station=="crafting_table") DrawCrafting();
            else if(WorldSimulation.IsContainer(Station))
            {
                var container=G.Container(StationPosition,Station);
                Label(new Rect(338,185,700,25),"Storage  •  Shift-click moves stacks",small);
                DrawInventorySlots(container.inventory,new Vector2(398,224),container.inventory.Slots.Length,9,54);
            }
            else if(Station.Contains("furnace") || Station=="smoker")DrawFurnace();
            else DrawSpecialStation();
            Label(new Rect(338,453,560,27),"BACKPACK",small);
            for(int i=9;i<36;i++) Slot(new Rect(398+(i-9)%9*54,490+(i-9)/9*54,50,50),inv,i);
            for(int i=0;i<9;i++) Slot(new Rect(398+i*54,673,50,50),inv,i);
            Label(new Rect(918,497,325,102),"Left click: move / merge\nRight click: split / place one\nShift-click: quick transfer\nQ in world: drop item",small);
            if(Button(new Rect(941,673,296,46),RecipesOpen?"Hide recipe book":"Recipe book"))RecipesOpen=!RecipesOpen;
            if(RecipesOpen)DrawRecipes();
        }
        void DrawCrafting()
        {
            int width=Station=="crafting_table"?3:2;
            Label(new Rect(580,181,350,25),width+" × "+width+" CRAFTING",small);
            for(int y=0;y<width;y++)for(int x=0;x<width;x++)
            {
                int index=y*width+x; Rect r=new Rect(580+x*54,222+y*54,50,50); DrawSlot(r);DrawItem(r,CraftGrid[index]); HandleStack(r,CraftGrid,index,false);
            }
            Label(new Rect(752,249,48,42),">",title);
            var recipe=CraftingLogic.MatchGrid(CraftGrid,width);
            Rect result=new Rect(815,240,66,66);DrawSlot(result);
            if(recipe!=null)
            {
                DrawItem(result,new ItemStack(recipe.Output,recipe.Count));
                if(Click(result,0))
                {
                    var output=new ItemStack(recipe.Output,recipe.Count);
                    if(Carried.Empty || Carried.id==output.id && Carried.count+output.count<=(Catalog.Item(output.id)?.MaxStack??64))
                    {
                        if(Carried.Empty)Carried=output;else Carried.count+=output.count;
                        for(int i=0;i<width*width;i++)if(!CraftGrid[i].Empty){CraftGrid[i].count--;if(CraftGrid[i].count<=0)CraftGrid[i].Clear();}
                        G.Sound("ui",G.Player.transform.position);
                    }
                }
            }
            Label(new Rect(942,206,287,168),"Gather logs. Craft planks, sticks and a crafting table. Use a table for 3 × 3 recipes.\n\nThe recipe book shows ingredients and crafts from your backpack.",small);
            string[] slots={"Head","Body","Legs","Feet"};
            for(int i=0;i<4;i++)
            {
                Rect r=new Rect(350,190+i*54,46,46);DrawSlot(r);DrawItem(r,G.Player.Armor[i]);
                Label(new Rect(405,198+i*54,95,25),slots[i],small);
                if(Click(r,0) && !G.Player.Armor[i].Empty){G.Player.Inventory.Add(G.Player.Armor[i]);G.Player.Armor[i]=new ItemStack();}
            }
            Label(new Rect(580,393,345,30),"Equip armor with right click while held",small);
        }
        void DrawFurnace()
        {
            var c=G.Container(StationPosition,Station);
            Slot(new Rect(601,208,58,58),c.inventory,0); Slot(new Rect(601,319,58,58),c.inventory,1);
            Slot(new Rect(805,254,70,70),c.inventory,2);
            Label(new Rect(500,218,96,30),"Input",small);Label(new Rect(500,333,96,30),"Fuel",small);
            Fill(new Rect(607,280,46,19),Ink);Fill(new Rect(607,280,46*Mathf.Clamp01(c.fuel/80),19),new Color(1,.52f,.14f));
            Fill(new Rect(686,275,87,17),Ink);Fill(new Rect(686,275,87*c.progress/10,17),Accent);
            Label(new Rect(945,216,275,160),"Smelt ores, cook food and make glass.\n\nFuel: coal, charcoal, logs, planks, blaze rods or lava.\n\nFuel burns while the world runs.",small);
        }
        void DrawSpecialStation()
        {
            var held=G.Player.Held; var item=Catalog.Item(held.id);
            DrawSlot(new Rect(387,222,92,92));DrawItem(new Rect(393,228,80,80),held);
            Label(new Rect(510,209,690,40),item?.Name??"Select a tool in the hotbar",text);
            if(Station=="enchanting_table")
            {
                Label(new Rect(510,254,680,44),"Enchant a tool or armor: 3 lapis + 3 levels",small);
                if(Button(new Rect(510,313,320,47),"Enchant selected item"))
                {
                    if(item!=null && item.Durability>0 && (G.Creative || G.Player.Level>=3 && G.Player.Inventory.Count("lapis_lazuli")>=3))
                    {
                        if(!G.Creative){G.Player.Inventory.Remove("lapis_lazuli",3);G.Player.XP=Mathf.Max(0,(G.Player.Level-3)*(G.Player.Level-3)*7);}
                        int bit=!string.IsNullOrEmpty(item.ArmorSlot)?2:item.Tool=="pickaxe"||item.Tool=="axe"||item.Tool=="shovel"?4:item.Tool=="bow"?16:1;
                        held.enchant |= bit | 32; Notify("Enchanted: "+(bit==2?"Protection":bit==4?"Efficiency":bit==16?"Power":"Sharpness")+" + Unbreaking");
                    }else Notify("Need a durable item, lapis and 3 levels");
                }
            }
            else if(Station=="anvil" || Station=="grindstone")
            {
                Label(new Rect(510,260,680,35),Station=="anvil"?"Repair to full durability for 2 iron ingots + 1 level":"Remove enchantments and recover 5 XP",small);
                if(Button(new Rect(510,313,320,47),Station=="anvil"?"Repair selected item":"Disenchant"))
                {
                    if(item!=null && item.Durability>0)
                    {
                        if(Station=="grindstone"){if(held.enchant!=0){held.enchant=0;G.AddXP(5);}}
                        else if(G.Creative || G.Player.Level>=1 && G.Player.Inventory.Remove("iron_ingot",2)){held.durability=item.Durability;if(!G.Creative)G.Player.XP=Mathf.Max(0,G.Player.XP-7);Notify("Repaired");}
                    }
                }
            }
            else if(Station=="smithing_table")
            {
                Label(new Rect(510,258,670,44),"Upgrade diamond equipment with a netherite ingot",small);
                if(Button(new Rect(510,314,320,47),"Upgrade to Netherite"))
                {
                    string target=held.id.Replace("diamond_","netherite_");
                    if(held.id.StartsWith("diamond_") && Catalog.Item(target)!=null && (G.Creative || G.Player.Inventory.Remove("netherite_ingot",1)))
                    {int enchant=held.enchant;G.Player.Inventory.Slots[G.Player.Selected]=new ItemStack(target){enchant=enchant};G.Player.RefreshHeld();Notify("Netherite upgrade complete");}
                    else Notify("Select diamond equipment and bring a netherite ingot");
                }
            }
            else if(Station=="brewing_stand")DrawBrewing();
            else if(Station=="stonecutter")
            {
                Label(new Rect(510,252,680,44),"Cut stone blocks into slabs (1 → 2) without a crafting grid",small);
                if(Button(new Rect(510,313,320,47),"Cut selected block"))
                {string output=held.id+"_slab";if(Catalog.Item(output)!=null){G.Player.Consume();G.Player.Inventory.Add(output,2);Notify("Cut 2 slabs");}}
            }
        }
        void DrawBrewing()
        {
            string[] outputs={"healing","regeneration","strength","speed","fire_resistance","night_vision"};
            string[] ingredients={"glistering_melon_slice","ghast_tear","blaze_powder","sugar","magma_cream","golden_carrot"};
            Label(new Rect(510,253,685,45),"Each brew: water bottle + nether wart + blaze powder + ingredient",small);
            for(int i=0;i<outputs.Length;i++)if(Button(new Rect(505+(i%3)*228,304+i/3*49,218,42),outputs[i].Replace('_',' ')))
            {
                string output="potion_"+outputs[i]; if(Catalog.Item(output)==null)output=outputs[i]+"_potion";
                var inv=G.Player.Inventory;
                bool valid=G.Creative || inv.Count("water_bottle")>=1 && inv.Count("nether_wart")>=1 && inv.Count("blaze_powder")>=(ingredients[i]=="blaze_powder"?2:1) && inv.Count(ingredients[i])>=1;
                if(valid && Catalog.Item(output)!=null)
                {
                    if(!G.Creative){inv.Remove("water_bottle",1);inv.Remove("nether_wart",1);inv.Remove("blaze_powder",1);inv.Remove(ingredients[i],1);}inv.Add(output,1);Notify("Brewed "+outputs[i]);
                }else Notify("Need water bottle, nether wart, blaze powder and "+ingredients[i].Replace('_',' '));
            }
        }
        void DrawRecipes()
        {
            Panel(new Rect(12,104,289,659),Ink);Label(new Rect(29,121,260,37),"RECIPE BOOK",text);
            recipeSearch=GUI.TextField(new Rect(26,171,260,37),recipeSearch,field);
            int width=Station=="crafting_table"?3:2;
            var list=Catalog.Recipes.Where(r=>(string.IsNullOrEmpty(r.Station)||r.Station=="crafting") && (r.Shapeless && CraftingLogic.Ingredients(r).Count<=width*width || r.Pattern!=null && r.Pattern.Length<=width && r.Pattern.All(row=>row.Split(' ').Length<=width)) && (recipeSearch=="" || (Catalog.Item(r.Output)?.Name??r.Output).IndexOf(recipeSearch,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
            recipeScroll=GUI.BeginScrollView(new Rect(21,219,271,523),recipeScroll,new Rect(0,0,249,list.Count*69),false,true);
            for(int i=0;i<list.Count;i++)
            {
                float y=i*69;if(y+68<recipeScroll.y||y>recipeScroll.y+523)continue;var r=list[i];
                bool can=CraftingLogic.CanCraft(r,G.Player.Inventory);Rect rect=new Rect(2,y,241,65);Fill(rect,can?new Color(.18f,.27f,.16f):PanelColor);
                DrawIcon(new Rect(8,y+9,43,43),r.Output);Label(new Rect(59,y+5,179,35),(Catalog.Item(r.Output)?.Name??r.Output)+" ×"+r.Count,new GUIStyle(small){normal={textColor=can?Accent:Muted},fontSize=15});
                Label(new Rect(60,y+39,174,22),can?"Click to craft":"Missing ingredients",new GUIStyle(small){fontSize=12});
                if(rect.Contains(Event.current.mousePosition))tooltip=string.Join(", ",CraftingLogic.Ingredients(r).GroupBy(x=>x).Select(x=>x.Count()+" "+x.Key.Replace('_',' ')));
                if(Click(rect,0)){if(CraftingLogic.Craft(r,G.Player.Inventory)){G.Sound("ui",G.Player.transform.position);G.Player.RefreshHeld();}else Notify("Missing ingredients or backpack full");}
            }
            GUI.EndScrollView();
        }
        void DrawWelcome()
        {
            Dim();Panel(new Rect(393,184,814,503),PanelColor);
            Label(new Rect(434,223,735,64),"WELCOME TO BLOCKLANDS",new GUIStyle(title){fontSize=35});
            Fill(new Rect(438,305,77,4),Accent);
            Label(new Rect(438,337,699,128),"A living block world, built from scratch.\n\nYour world begins in Creative. Open the inventory for every block, tool and spawn egg. Explore the Nether and challenge the dragon in the End.",new GUIStyle(text){wordWrap=true,fontSize=21});
            Label(new Rect(438,497,698,53),"WASD  Move     Mouse  Look     Space  Jump     E  Inventory\nDouble Space  Flight     F4  Game mode     F8  Director",small);
            if(Button(new Rect(438,579,328,59),"ENTER YOUR WORLD",true)){WelcomeOpen=false;GUI.FocusControl(null);}
            if(Button(new Rect(790,579,370,59),"Fresh Survival start")){G.SetMode(false,true);}
        }
        void DrawPause()
        {
            Dim();Panel(new Rect(540,162,520,578),PanelColor);Label(new Rect(568,190,464,54),"GAME PAUSED",title);
            string[] labels={"Back to game","Save world","Director / testing tools","Controls","Quit to desktop"};
            for(int i=0;i<labels.Length;i++)if(Button(new Rect(580,275+i*65,440,53),labels[i],i==0))
            {
                if(i==0)CloseAll();if(i==1)G.Save();if(i==2){CloseAll();DirectorOpen=true;}if(i==3){CloseAll();WelcomeOpen=true;}
                if(i==4){G.Save(false);
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                }
            }
            Label(new Rect(577,640,445,61),"Autosaves every 60 seconds and on exit.\nWorld: seed "+G.World.Seed,small);
        }
        void DrawModes()
        {
            Dim();Panel(new Rect(445,292,710,280),PanelColor);Label(new Rect(481,316,635,44),"SELECT GAME MODE",title);
            if(Button(new Rect(481,396,295,64),"CREATIVE",G.Creative))G.SetMode(true);
            if(Button(new Rect(801,396,315,64),"SURVIVAL",!G.Creative))G.SetMode(false);
            Label(new Rect(484,489,632,51),"Switching keeps your inventory. Use the welcome screen's fresh Survival option to start with empty pockets.",small);
        }
        void DrawDeath()
        {
            Fill(new Rect(0,0,1600,900),new Color(.31f,.04f,.05f,.78f));Label(new Rect(400,283,800,85),"YOU DIED",new GUIStyle(title){fontSize=55,alignment=TextAnchor.MiddleCenter});
            Label(new Rect(400,378,800,47),"Defeated by "+G.Player.DeathReason,centered);
            if(Button(new Rect(595,472,410,60),"RESPAWN"))G.Respawn();
            Label(new Rect(400,561,800,70),"Your dropped items remain in the world for ten minutes.",centered);
        }
        void DrawDirector()
        {
            Dim();Panel(new Rect(210,90,1180,695),PanelColor);Label(new Rect(242,111,800,46),"DIRECTOR",title);
            Label(new Rect(243,160,940,35),"Fast access for recording and exploration. World-altering tools require Creative.",small);
            if(Button(new Rect(1320,111,42,37),"X"))CloseAll();
            if(!G.Creative)
            {
                Label(new Rect(268,257,1050,140),"You are in Survival. The Creative catalog, creature spawning and travel shortcuts are disabled.\nUse F4 to change mode, or return to your adventure.",new GUIStyle(text){wordWrap=true});
                if(Button(new Rect(265,451,360,62),"Return to game"))CloseAll();return;
            }
            string[] dims={"Overworld","Nether","End"};
            for(int i=0;i<3;i++)if(Button(new Rect(243+i*235,210,221,46),dims[i],(int)G.World.Dimension==i)){CloseAll();G.Travel((DimensionId)i,true);}
            if(Button(new Rect(971,210,180,46),"Day")){G.DayTime=.25f;}
            if(Button(new Rect(1164,210,198,46),"Night")){G.DayTime=.75f;}
            string[] structures=G.World.Dimension==DimensionId.Overworld?new[]{"village","stronghold","ruined_portal","mineshaft"}:G.World.Dimension==DimensionId.Nether?new[]{"fortress","bastion"}:new[]{"end_city","end_exit","end_gateway"};
            Label(new Rect(246,279,800,26),"VISIT STRUCTURES",small);
            for(int i=0;i<structures.Length;i++)if(Button(new Rect(243+i*233,316,219,44),structures[i].Replace('_',' ')))
            {Vector3 pos=G.World.LocateStructure(structures[i]);if(structures[i]=="end_exit"||structures[i]=="end_gateway")pos+=Vector3.right*4;G.World.EnsureAround(pos,1);G.Player.Teleport(pos+Vector3.up*2);CloseAll();}
            Label(new Rect(246,386,200,30),"SPAWN CREATURES",small);
            MobSearch=GUI.TextField(new Rect(483,379,418,38),MobSearch,field);
            var mobs=G.Mobs.Definitions.Where(d=>d.Name.IndexOf(MobSearch,StringComparison.OrdinalIgnoreCase)>=0 || d.Key.IndexOf(MobSearch,StringComparison.OrdinalIgnoreCase)>=0).ToList();
            mobScroll=GUI.BeginScrollView(new Rect(243,434,871,275),mobScroll,new Rect(0,0,848,Mathf.CeilToInt(mobs.Count/4f)*57),false,true);
            for(int i=0;i<mobs.Count;i++)
            {
                var r=new Rect(i%4*210,i/4*57,201,49); if(Button(r,mobs[i].Name,mobs[i].Boss))
                {var spawned=G.Mobs.Spawn(mobs[i].Key,G.Player.transform.position+G.Player.transform.forward*(mobs[i].Boss?18:4)+Vector3.up*(mobs[i].Boss?8:1));Notify(spawned!=null?"Spawned "+mobs[i].Name:"Could not spawn "+mobs[i].Name+". Clear creatures or defeat a boss to free capacity.");}
            }
            GUI.EndScrollView();
            if(Button(new Rect(1140,434,221,49),"Clear creatures"))G.Mobs.Clear(false);
            if(Button(new Rect(1140,498,221,49),G.Player.Flying?"Disable flight":"Enable flight"))G.Player.Flying=!G.Player.Flying;
            if(Button(new Rect(1140,562,221,49),G.Atmosphere.Raining?"Clear weather":"Rain"))G.Atmosphere.Raining=!G.Atmosphere.Raining;
            Label(new Rect(1143,628,213,26),"Render distance: "+G.World.RenderDistance,small);
            if(Button(new Rect(1141,668,100,36),"−")){G.World.RenderDistance=Mathf.Max(2,G.World.RenderDistance-1);PlayerPrefs.SetInt("Astra.RenderDistance",G.World.RenderDistance);}
            if(Button(new Rect(1259,668,100,36),"+")){G.World.RenderDistance=Mathf.Min(10,G.World.RenderDistance+1);PlayerPrefs.SetInt("Astra.RenderDistance",G.World.RenderDistance);}
            Label(new Rect(245,736,900,28),$"Seed {G.World.Seed}   •   {Catalog.Blocks.Count} blocks   •   {Catalog.Recipes.Count} recipes   •   Save: {Path.GetFileName(G.SavePath)}",small);
        }
        void DrawConsole()
        {
            Panel(new Rect(18,405,1100,401),new Color(.035f,.045f,.055f,.92f));
            for(int i=Math.Max(0,history.Count-11);i<history.Count;i++)Label(new Rect(35,425+(i-Math.Max(0,history.Count-11))*28,1060,27),history[i],small);
            GUI.SetNextControlName("command");command=GUI.TextField(new Rect(23,813,1540,49),command,field);
            if(focusConsole){GUI.FocusControl("command");focusConsole=false;}
            if(Event.current.type==EventType.KeyDown && (Event.current.keyCode==KeyCode.Return||Event.current.keyCode==KeyCode.KeypadEnter))
            {ExecuteCommand(command);command="";ConsoleOpen=false;GUI.FocusControl(null);Event.current.Use();}
        }
        public void ExecuteCommand(string input)
        {
            var args=input.Trim().TrimStart('/').Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);if(args.Length==0)return;
            string cmd=args[0].ToLowerInvariant();
            if(cmd=="help"){Notify("/gamemode creative|survival, /give id count, /summon mob, /time set day|night, /weather clear|rain, /tp x y z, /locate structure|biome name, /difficulty 0..3, /save, /kill");return;}
            if(cmd=="gamemode" && args.Length>1){G.SetMode(args[1]=="creative"||args[1]=="1");return;}
            if(cmd=="save"){G.Save();return;}
            if(cmd=="kill"){if(G.Creative)G.SetMode(false);G.Player.Damage(1000,"a command");return;}
            if(cmd=="difficulty"&&args.Length>1){if(int.TryParse(args[1],out int n))G.Difficulty=Mathf.Clamp(n,0,3);else G.Difficulty=Mathf.Max(0,Array.IndexOf(new[]{"peaceful","easy","normal","hard"},args[1]));Notify("Difficulty: "+G.Difficulty);return;}
            if(!G.Creative){Notify("This command requires Creative mode");return;}
            if(cmd=="give"&&args.Length>1){int n=args.Length>2&&int.TryParse(args[2],out int amount)?Mathf.Clamp(amount,1,2304):1;if(Catalog.Item(args[1])!=null){G.Player.Inventory.Add(args[1],n);Notify("Given "+n+" "+args[1]);}else Notify("Unknown item: "+args[1]);}
            else if(cmd=="summon"&&args.Length>1)G.Mobs.Spawn(args[1],G.Player.transform.position+G.Player.transform.forward*5+Vector3.up);
            else if(cmd=="time"&&args.Length>1){string t=args[args.Length-1];G.DayTime=t=="night"?.75f:t=="day"?.25f:float.TryParse(t,out float ticks)?Mathf.Repeat(ticks/24000f,1):.25f;}
            else if(cmd=="weather"&&args.Length>1)G.Atmosphere.Raining=args[1]!="clear";
            else if(cmd=="tp"&&args.Length>=4&&float.TryParse(args[1],out float x)&&float.TryParse(args[2],out float y)&&float.TryParse(args[3],out float z))
            {var p=new Vector3(x,y,z);G.World.EnsureAround(p,1);G.Player.Teleport(p);}
            else if(cmd=="locate"&&args.Length>=3)
            {var p=args[1]=="biome"?G.World.LocateBiome(string.Join("_",args.Skip(2))):G.World.LocateStructure(args[2]);Notify($"{args[2]}: {p.x:F0} {p.y:F0} {p.z:F0}");}
            else if(cmd=="dimension"&&args.Length>1&&Enum.TryParse<DimensionId>(args[1],true,out var dim))G.Travel(dim,true);
            else if(cmd!="give")Notify("Unknown command. Type /help");
        }
        void DrawInventorySlots(Inventory inventory,Vector2 origin,int count,int cols,float stride)
        {for(int i=0;i<Mathf.Min(count,inventory.Slots.Length);i++)Slot(new Rect(origin.x+i%cols*stride,origin.y+i/cols*stride,stride-4,stride-4),inventory,i);}
        void Slot(Rect r,Inventory inventory,int index)
        {
            DrawSlot(r,inventory==G.Player.Inventory && index==G.Player.Selected);DrawItem(r,inventory.Slots[index]);
            if(r.Contains(MouseGUI) && !inventory.Slots[index].Empty)tooltip=(Catalog.Item(inventory.Slots[index].id)?.Name??inventory.Slots[index].id)+(inventory.Slots[index].enchant!=0?"\nEnchanted":"");
            if(Event.current.type==EventType.MouseDown && r.Contains(MouseGUI) && (Keyboard.current?.leftShiftKey.isPressed??false))
            {
                var s=inventory.Slots[index];if(!s.Empty)
                {
                    Inventory dest=inventory==G.Player.Inventory && (WorldSimulation.IsContainer(Station)||Station.Contains("furnace")||Station=="smoker")?G.Container(StationPosition,Station).inventory:G.Player.Inventory;
                    if(dest!=inventory){int left=dest.Add(s);s.count=left;if(left==0)s.Clear();}
                    else
                    {
                        int start=index<9?9:0,end=index<9?36:9;
                        for(int j=start;j<end;j++)if(inventory.Slots[j].Empty){inventory.Slots[j]=s;inventory.Slots[index]=new ItemStack();break;}
                    }
                }
                Event.current.Use();return;
            }
            HandleStack(r,inventory.Slots,index,inventory==G.Player.Inventory);
        }
        void HandleStack(Rect r,ItemStack[] slots,int index,bool hotbar)
        {
            if(Event.current.type!=EventType.MouseDown || !r.Contains(MouseGUI)||Event.current.button>1)return;
            var stack=slots[index];bool right=Event.current.button==1;
            if(Carried.Empty)
            {
                if(!stack.Empty)
                {
                    if(right){Carried=stack.Clone();Carried.count=(stack.count+1)/2;stack.count-=Carried.count;if(stack.Empty)stack.Clear();}
                    else{Carried=stack;slots[index]=new ItemStack();}
                }
                if(hotbar&&index<9)G.Player.Selected=index;
            }
            else
            {
                int max=Catalog.Item(Carried.id)?.MaxStack??64;
                if(stack.Empty){slots[index]=Carried.Clone();slots[index].count=right?1:Carried.count;Carried.count-=slots[index].count;if(Carried.Empty)Carried.Clear();}
                else if(stack.id==Carried.id&&stack.enchant==Carried.enchant&&stack.durability==Carried.durability)
                {int n=Math.Min(right?1:Carried.count,Math.Max(0,max-stack.count));stack.count+=n;Carried.count-=n;if(Carried.Empty)Carried.Clear();}
                else if(!right){slots[index]=Carried;Carried=stack;}
            }
            G.Player.RefreshHeld();Event.current.Use();
        }
        void DrawSlot(Rect r,bool selected=false)
        {Fill(r,selected?Accent:Border);Fill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),SlotColor);Fill(new Rect(r.x+3,r.y+3,r.width-6,2),new Color(0,0,0,.5f));if(selected)Fill(new Rect(r.x+2,r.y+r.height-5,r.width-4,3),Accent);}
        void DrawItem(Rect r,ItemStack stack)
        {
            if(stack==null||stack.Empty)return;DrawIcon(new Rect(r.x+5,r.y+4,r.width-10,r.height-9),stack.id);
            if(stack.count>1)Label(new Rect(r.x+4,r.y+21,r.width-7,r.height-23),stack.count.ToString(),number);
            var def=Catalog.Item(stack.id);
            if(def!=null&&def.Durability>0&&stack.durability<def.Durability){Fill(new Rect(r.x+7,r.y+r.height-7,r.width-14,3),Color.black);Fill(new Rect(r.x+7,r.y+r.height-7,(r.width-14)*Mathf.Clamp01(stack.durability/(float)def.Durability),3),Accent);}
            if(stack.enchant!=0)Fill(new Rect(r.x+4,r.y+4,4,r.height-8),new Color(.73f,.39f,.92f,.7f));
        }
        void DrawIcon(Rect r,string id){var icon=VisualAssets.Icon(id);if(icon!=null)GUI.DrawTexture(r,icon,ScaleMode.ScaleToFit);}
        void TintIcon(Rect r,Texture2D tex,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,tex);GUI.color=old;}
        void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        void Panel(Rect r,Color color){Fill(new Rect(r.x+5,r.y+6,r.width,r.height),new Color(0,0,0,.3f));Fill(r,Border);Fill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),color);Fill(new Rect(r.x+3,r.y+3,r.width-6,2),new Color(.65f,.68f,.69f,.15f));}
        void Label(Rect r,string value,GUIStyle style){GUI.Label(r,value,style);}
        bool Button(Rect r,string value,bool selected=false)
        {
            bool hover=r.Contains(Event.current.mousePosition);Fill(r,selected?Accent:hover?new Color(.48f,.52f,.57f):Border);
            Fill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),selected?new Color(.25f,.37f,.19f):hover?new Color(.27f,.30f,.34f):new Color(.22f,.24f,.27f));
            return GUI.Button(r,value,button);
        }
        bool Click(Rect r,int mouse){if(Event.current.type==EventType.MouseDown&&Event.current.button==mouse&&r.Contains(Event.current.mousePosition)){Event.current.Use();return true;}return false;}
        void Dim(){Fill(new Rect(0,0,1600,900),new Color(.01f,.02f,.035f,.65f));}
    }
}
