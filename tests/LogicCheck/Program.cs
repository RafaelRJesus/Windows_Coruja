using System;
using System.Collections.Generic;
using System.IO;
using Coruja.Logic;

// Verificação rápida da lógica: passa por todas as animações e simula 30 min acordada.
var path = Path.Combine(Path.GetTempPath(), $"coruja-check-{Guid.NewGuid()}.json");
var settings = new Settings(path);
int failures = 0;
void Check(bool ok, string what)
{
    Console.WriteLine($"{(ok ? "ok  " : "FALHOU")} {what}");
    if (!ok) failures++;
}

// Configurações
Check(settings.Mode == LimitMode.None && settings.Deadline(DateTime.Now) == null, "sem limite não tem prazo");
settings.Data.Mode = (int)LimitMode.Timer; settings.Data.TimerMinutes = 90; settings.Save();
var now = new DateTime(2026, 11, 16, 10, 0, 0);
Check(new Settings(path).Deadline(now) == now.AddMinutes(90), "temporizador salvo e relido");
settings.Data.Mode = (int)LimitMode.Clock; settings.Data.ClockMinutes = 9 * 60;
Check(settings.Deadline(now) == new DateTime(2026, 11, 17, 9, 0, 0), "horário que já passou vale para amanhã");
Check(Settings.FormatRemaining(TimeSpan.FromSeconds(3661.2)) == "01:01:02", "formato do tempo restante");
settings.Data.Mode = 0;

// Animador
var a = new Animator(settings);
double moved = 0;
a.MoveWindow = dx => { moved += dx; return true; };
a.CanWalk = () => true;
a.Wake();
foreach (Activity act in Enum.GetValues(typeof(Activity)))
{
    a.Play(act);
    for (int i = 0; i < 400; i++) a.Update(1.0 / 30);
}
Check(true, "todas as animações rodaram sem erro");

var seen = new HashSet<Activity>();
a.Play(Activity.Idle, 0);
for (int i = 0; i < 30 * 60 * 30; i++)
{
    a.Update(1.0 / 30);
    seen.Add(a.Activity);
}
Console.WriteLine("     vistas em 30 min: " + string.Join(", ", seen));
Check(seen.Count >= 6, "variedade de animações aleatórias");
Check(a.Particles.Count <= 40, "no máximo 40 partículas");

a.Sleep();
for (int i = 0; i < 200; i++) a.Update(1.0 / 30);
Check(a.Activity == Activity.Sleeping && a.Nest > 0.95, "dorme no ninho depois do pôr do sol");
Check(a.DesiredFps == 8, "dormindo usa só 8 quadros/s");

// Tempo sem atividade: a tecla F15 da própria coruja não conta como você
var idle = new IdleTracker();
idle.Update(1000, 0, 1000);
Check(idle.Update(1000, 0, 5000) == 4, "conta o tempo sem atividade");
Check(idle.Update(6010, 6000, 7000) == 6, "ignora a tecla F15 da coruja");
Check(idle.Update(8000, 6000, 8500) == 0.5, "atividade sua zera o contador");

// Reações a você
Animator Fresh()
{
    var an = new Animator(settings) { CanWalk = () => false };
    an.Wake();
    for (int i = 0; i < 200; i++) an.Update(1.0 / 30);   // termina o nascer do sol
    return an;
}
void Run(Animator an, double seconds)
{
    for (int i = 0; i < seconds * 30; i++) an.Update(1.0 / 30);
}

var s1 = Fresh();
s1.CursorDistance = 3; s1.CursorSpeed = 40; s1.Update(1.0 / 30);
Check(s1.Activity != Activity.Startle, "mouse rápido longe não assusta");
s1.CursorDistance = 0.5; s1.Update(1.0 / 30);
Check(s1.Activity == Activity.Startle, "mouse rápido perto assusta");
Run(s1, 2);
s1.Update(1.0 / 30);
Check(s1.Activity != Activity.Startle, "susto espera 2 minutos para repetir");

var s2 = Fresh();
s2.HeadPat();
Check(s2.Activity == Activity.HeadPat, "cafuné na cabeça");

var s3 = Fresh();
bool dizzy = false;
for (int i = 0; i < 5; i++) dizzy = s3.RegisterClick();
Run(s3, 0.5);
Check(dizzy && s3.Activity == Activity.Dizzy && s3.DizzyStars > 0.5, "5 cliques seguidos deixam tonta");

var s4 = Fresh();
foreach (double x in new[] { 0.2, 0.8, 0.2, 0.8, 0.2 }) { s4.BellyHover(x); s4.Update(1.0 / 30); }
Check(s4.Activity == Activity.Tickle, "vai e volta na barriga faz cócegas");

var s5 = Fresh();
s5.UserIdleSeconds = Animator.AwaySeconds + 1; s5.Update(1.0 / 30);
for (int i = 0; i < 30 * 120 && s5.Activity != Activity.Doze; i++) s5.Update(1.0 / 30);
Check(s5.Activity == Activity.Doze, "cochila quando você sai");
Run(s5, 30);
Check(s5.Activity == Activity.Doze, "continua cochilando enquanto você não volta");
s5.UserIdleSeconds = 0; s5.Update(1.0 / 30);
Check(s5.Activity == Activity.WelcomeBack, "comemora quando você volta");

settings.Data.WaterMinutes = 5;
var s6 = Fresh();
s6.UserIdleSeconds = 0;
for (int i = 0; i < 30 * 60 * 8 && s6.Activity != Activity.Water; i++) s6.Update(1.0 / 30);
Check(s6.Activity == Activity.Water, "pede água depois do tempo de atividade");
Check(s6.WaterClick() && s6.Activity == Activity.Drink, "clique na hora da água: bebe junto");
Run(s6, 3);
Check(s6.Activity != Activity.Drink, "termina de beber");

File.Delete(path);
Console.WriteLine(failures == 0 ? "Tudo certo." : $"{failures} verificação(ões) falharam.");
return failures == 0 ? 0 : 1;
