// Render a read-only side panel in the blank space to the left of ITEM.
// Keep the native cursor, actions, ammo and inventory as the only source of truth.
struct Loadout {
    int hp=0,sel=-1,slot[10]={};bool visible=false;
};
static Loadout bagView;
static bool showKit=re2move::setting("RE2_KIT",1,0,1);
static void inventory(const goals::Snapshot& s) {
    Loadout data;
    const unsigned m=re2pal::hp+0x5df6;
    data.visible=showKit && s.inventory && s.scene==6 && s.life>0 && s.life<=200 && tracker.started;
    if(data.visible){
        data.hp=s.life;data.sel=psx_read_byte(m+12);
        for(int j=0;j<10;j++)data.slot[j]=psx_read_half(re2pal::bag+j*4);
    }
    std::lock_guard<std::mutex> guard(mx);bagView=data;
}
static const char* itemName(int id){
    static const char* table[]={
    "Empty","Knife","Handgun","Handgun","Custom pistol","Magnum","Custom magnum","Shotgun","Custom shotgun","Launcher","Launcher","Launcher","Bow gun","S.A.A.","Spark shot","Submachine gun","Flamethrower","Rocket launcher","Gatling gun","Special weapon",
    "Handgun rounds","Shells","Magnum rounds","Fuel","Grenade rounds","Flame rounds","Acid rounds","SMG rounds","Spark rounds","Bolts","Ink ribbon","Small key","Pistol parts","Magnum parts","Shotgun parts","First aid spray","Chemical","Chemical",
    "Green herb","Red herb","Blue herb","Herb mixture","Herb mixture","Herb mixture","Herb mixture","Herb mixture","Herb mixture"};
    if(id>=0 && id<int(sizeof(table)/sizeof(table[0])))return table[id];
    switch(id){
    case 47:return "Lighter";case 48:return "Lockpick";case 49:return "Picture";
    case 56:case 57:return "Blue stone";case 63:return "Box key";case 64:return "Detonator";case 65:return "Plastic bomb";case 66:return "Armed bomb";case 67:return "Crank";
    case 77:return "Fuse case";case 78:return "Vaccine";case 79:return "Cartridge";case 81:return "Base vaccine";case 82:return "G-virus";case 83:return "Special key";case 84:case 85:return "Joint plug";case 86:return "Cord";case 88:return "Cabin key";
    case 93:case 94:return "Panel key";case 95:return "Power room key";case 98:return "Master key";case 99:return "Platform key";
    case 50:return "Valve handle";case 51:return "Red jewel";case 52:case 53:return "Key card";
    case 54:case 55:case 58:return "Stone";case 59:case 60:case 61:case 62:return "Chess plug";
    case 68:case 69:case 70:case 80:case 87:return "Film";case 71:return "Unicorn medal";
    case 72:case 73:return "Medal";case 74:return "Cogwheel";case 75:return "Manhole opener";case 76:return "Main fuse";
    case 89:return "Spade key";case 90:return "Diamond key";case 91:return "Heart key";case 92:return "Club key";
    case 96:return "MO disk";case 97:return "Lab card key";
    default:return id>=100?"--":"Key item";
    }
}

