// SDL3 is linked statically. Only polled by the foreground launcher.
// No input is recorded; free the pad before the game takes focus.
#include <SDL3/SDL.h>
#include <stdint.h>
static SDL_Gamepad *pad;
static int live;
static Uint64 nextScan;
__declspec(dllexport) const char * __cdecl pollPad(int *s) {
    for(int i=0;i<7;i++) s[i]=0;
    if(!live){
        SDL_SetHint(SDL_HINT_JOYSTICK_HIDAPI,"1");
        SDL_SetHint(SDL_HINT_JOYSTICK_RAWINPUT,"0");
        SDL_SetHint(SDL_HINT_JOYSTICK_HIDAPI_XBOX,"1");
        if(!SDL_Init(SDL_INIT_GAMEPAD|SDL_INIT_JOYSTICK)) return 0;
        live=1;nextScan=0;
    }
    SDL_PumpEvents();
    SDL_FlushEvents(SDL_EVENT_FIRST, SDL_EVENT_LAST);
    if(pad && !SDL_GamepadConnected(pad)){
        SDL_CloseGamepad(pad);pad=0; nextScan=0;
    }
    if(!pad && SDL_GetTicks()>=nextScan){
        nextScan=SDL_GetTicks()+750;
        int n=0;SDL_JoystickID *ids=SDL_GetGamepads(&n);
        for(int i=0;ids && i<n && !pad;i++)pad=SDL_OpenGamepad(ids[i]);
        SDL_free(ids);
    }
    if(!pad) return 0;
    SDL_UpdateGamepads();
    for(int i=0;i<15;i++) if(SDL_GetGamepadButton(pad,(SDL_GamepadButton)i))s[0]|=(1<<i);
    for(int i=0;i<6;i++)s[i+1]=SDL_GetGamepadAxis(pad,(SDL_GamepadAxis)i);
    return SDL_GetGamepadName(pad);
}
__declspec(dllexport) void __cdecl releasePad(void) {
    if(pad) SDL_CloseGamepad(pad);
    pad=0;
    if(live) SDL_Quit();
    live=0;
}
