// NativeActivity <-> .NET for Android managed entry bridge for Game Machine (Raylib 5.5)
// Created by Ariana Mischa Fadhila — Syubadubin Studios
#include <stddef.h>
#include <stdint.h>
#include <unistd.h>
#include <android/log.h>

typedef void (*GameMachineMainFn)(void);
static volatile GameMachineMainFn g_managed_main = NULL;

__attribute__((visibility("default")))
void GameMachine_RegisterMain(GameMachineMainFn fn)
{
    g_managed_main = fn;
    __android_log_print(ANDROID_LOG_INFO, "GameMachine", "Registered managed entry callback: %p", (void *)fn);
}

int main(int argc, char *argv[])
{
    (void)argc;
    (void)argv;

    // Wait briefly in case android_main thread starts before RegisterMain returns
    for (int i = 0; i < 300 && g_managed_main == NULL; i++)
    {
        usleep(10000);
    }

    GameMachineMainFn fn = g_managed_main;
    if (fn != NULL)
    {
        __android_log_print(ANDROID_LOG_INFO, "GameMachine", "Entering managed GameMachine LauncherApp...");
        fn();
        __android_log_print(ANDROID_LOG_INFO, "GameMachine", "Managed GameMachine LauncherApp exited cleanly.");
    }
    else
    {
        __android_log_print(ANDROID_LOG_ERROR, "GameMachine", "FATAL: Managed main callback was never registered.");
    }
    return 0;
}
