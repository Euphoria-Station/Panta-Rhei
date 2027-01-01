using Content.Server._DV.Traits.Assorted;
using Content.Server.Atmos.Rotting;
using Content.Server.Hands.Systems;
using Content.Server.Medical.Components;
using Content.Shared._DV.Medical;
using Content.Shared._DV.Traits.Assorted;
using Content.Shared.Atmos;
using Content.Shared.Body.Components;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.GameTicking;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.Labels.EntitySystems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Paper;
using Content.Shared.Temperature.Components;
using Content.Shared.Traits.Assorted;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Content.Server.Medical;

public sealed partial class HealthAnalyzerSystem : EntitySystem
{
    private static readonly Regex TemplateInsert = new(@"\{([\w.]+)\}", RegexOptions.Compiled);

    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly LabelSystem _label = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
    [Dependency] private readonly PaperSystem _paper = default!;
    [Dependency] private readonly SharedGameTicker _gameTicker = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    #region Euphoria: Add basic diagnostics and patient alerts to printout.
    [Dependency] private readonly UnborgableSystem _unborgable = default!;
    [Dependency] private readonly RedshirtSystem _redshirt = default!;
    [Dependency] private readonly UncloneableSystem _uncloneable = default!;
    [Dependency] private readonly RottingSystem _rottingSystem = default!;
    #endregion

    public void InitializeReportPrinting()
    {
        SubscribeLocalEvent<HealthAnalyzerComponent, HealthAnalyzerPrintReportMessage>(OnPrint);
    }

    private void OnPrint(Entity<HealthAnalyzerComponent> entity, ref HealthAnalyzerPrintReportMessage args)
    {
        var printer = entity.Comp;
        // Prevent users from printing too quickly
        if (printer.PrintAllowedAfter >= _timing.CurTime)
            return;

        HealthAnalyzerComponent? analyzer = null;
        if (!Resolve(entity.Owner, ref analyzer))
            return;

        // The health analyzer UI disables the button when the patient is invalid or out of range
        if (analyzer.ScannedEntity is not { Valid: true } patient)
            return;

        var user = args.Actor;
        if (!IsInRange(patient, user, analyzer.MaxScanRange))
            return;

        // Create slip of paper according to template
        var paper = Spawn(printer.PrintTemplate, Transform(user).Coordinates);
        ComposePatientRecord(paper, user, patient);
        _label.Label(paper, GetEntityName(patient));
        _hands.PickupOrDrop(user, paper);
        _audio.PlayPvs(entity.Comp.PrintReportSound, user);

        // Start cooldown
        printer.PrintAllowedAfter = _timing.CurTime + printer.PrintCooldown;
    }

    private bool IsInRange(EntityUid patient, EntityUid user, float? maxScanRange)
    {
        if (maxScanRange == null)
        {
            return true;
        }

        return _transformSystem.InRange(
            (patient, Transform(patient)),
            (user, Transform(user)),
            maxScanRange.Value
        );
    }

    private void ComposePatientRecord(EntityUid uid, EntityUid responder, EntityUid patient)
    {
        PaperComponent? paper = null;
        DamageableComponent? damageable = null;
        if (!Resolve(uid, ref paper) || !Resolve(patient, ref damageable))
        {
            return;
        }

        var template = paper.Content;

        // Anything in this dictionary can be interpolated into the print template
        Dictionary<string, Func<string>> inserts = new()
        {
            { "patient.name", () => GetEntityName(patient) },
            { "patient.species", () => GetEntitySpecies(patient) },
            { "responder.name", () => GetEntityName(responder) },
            { "roundTime", () => (_timing.CurTime - _gameTicker.RoundStartTimeSpan).ToString(@"hh\:mm") },
            { "damageList", () => ComposeDamageList((patient, damageable)) },
            #region Euphoria: Add basic diagnostics and patient alerts to printout}
            { "summary.status", () => GetMobState(patient) },
            { "summary.temperature", () => GetTemperature(patient) },
            { "summary.bloodLevel", () => GetBloodLevel(patient) },
            { "summary.damage", () => _damageable.GetPositiveDamage((patient,damageable)).GetTotal().ToString() },
            { "alerts", () => ComposeAlerts(patient) },
            #endregion
        };

        var content = TemplateInsert.Replace(template,
            match =>
            {
                var key = match.Groups[1].Value;
                if (inserts.TryGetValue(key, out var value))
                {
                    return value.Invoke();
                }

                return match.Value;
            });

        _paper.SetContent((uid, paper), content);
    }

    private string ComposeDamageList(Entity<DamageableComponent> ent)
    {
        var damages = _damageable.GetPositiveDamage(ent);
        if (damages.GetTotal() <= 0)
        {
            return Loc.GetString("health-analyzer-printout-damage-none");
        }

        var report = new FormattedMessage();
        var groupDamages = damages.GetDamagePerGroup(_prototypes);

        var groups = groupDamages.OrderByDescending(entry => entry.Value);
        var damage = damages.DamageDict;
        foreach (var (groupId, groupDamage) in groups)
        {
            if (groupDamage <= 0)
            {
                continue;
            }

            var group = _prototypes.Index(groupId);

            // Group header
            var groupTitleText = Loc.GetString(
                "health-analyzer-printout-damage-group-text",
                ("damageGroup", group.LocalizedName),
                ("amount", groupDamage)
            );
            report.AddMarkupPermissive(groupTitleText);
            report.PushNewline();

            // List individual damage types
            foreach (var type in group.DamageTypes)
            {
                var amount = damage.GetValueOrDefault(type, 0);
                if (amount <= 0)
                {
                    continue;
                }

                report.AddMarkupPermissive(Loc.GetString(
                    "health-analyzer-printout-damage-type-text",
                    ("damageType", _prototypes.Index(type).LocalizedName),
                    ("amount", amount)
                ));
                report.PushNewline();
            }
        }

        return report.ToMarkup();
    }

    private string GetEntityName(EntityUid uid)
    {
        return HasComp<MetaDataComponent>(uid)
            ? Identity.Name(uid, EntityManager)
            : Loc.GetString("health-analyzer-window-entity-unknown-text");
    }

    private string GetEntitySpecies(EntityUid uid)
    {
        return Loc.GetString(
            TryComp<HumanoidProfileComponent>(uid, out var appearance)
                ? _prototypes.Index(appearance.Species).Name
                : "health-analyzer-window-entity-unknown-species-text"
        );
    }
    #region Euphoria: Add basic diagnostics and patient alerts to printout

    private string GetMobState(EntityUid patient)
    {
        if (!TryComp<MobStateComponent>(patient, out var mobStateComponent))
            return Loc.GetString("health-analyzer-window-entity-unknown-text");

        return Loc.GetString(
            mobStateComponent.CurrentState switch
            {
                MobState.Alive => "health-analyzer-window-entity-alive-text",
                MobState.Critical => "health-analyzer-window-entity-critical-text",
                MobState.Dead => "health-analyzer-window-entity-dead-text",
                _ => "health-analyzer-window-entity-unknown-text",
            }
        );
    }

    private string GetTemperature(EntityUid patient)
    {
        float temperature = float.NaN;
        if (TryComp<TemperatureComponent>(patient, out var temp))
            temperature = temp.CurrentTemperature;

        return !float.IsNaN(temperature)
                ? $"{temperature - Atmospherics.T0C:F1} °C"
                : Loc.GetString("health-analyzer-window-entity-unknown-value-text");
    }

    private string GetBloodLevel(EntityUid patient)
    {
        float bloodLevel = HasComp<BloodstreamComponent>(patient) ? _bloodstreamSystem.GetBloodLevel(patient) : float.NaN;

        return !float.IsNaN(bloodLevel)
            ? $"{bloodLevel * 100:F1} %"
            : Loc.GetString("health-analyzer-window-entity-unknown-value-text");
    }

    private string ComposeAlerts(EntityUid patient)
    {
        StringBuilder alerts = new StringBuilder();
        var isDead = TryComp<MobStateComponent>(patient, out var mobStateComponent) && mobStateComponent.CurrentState == MobState.Dead;

        if (TryComp<UnrevivableComponent>(patient, out var unrevivableComp) && unrevivableComp.Analyzable)
            alerts.AppendLine(Loc.GetString("health-analyzer-window-entity-unrevivable-text-short"));

        /* There's no need for the printout to include the bleeding alert, and
         * it might distract from other important information at a glance.
        if (TryComp<BloodstreamComponent>(patient, out var bloodstream) && bloodstream.BleedAmount > 0)
        alerts.AppendLine(Loc.GetString("health-analyzer-window-entity-bleeding-text"));
         */

        // Technically possible to be rotting and alive with admemes, and this is examinable, so put it in the printout.
        if (_rottingSystem.IsRotten(patient))
            alerts.AppendLine(Loc.GetString(_rottingSystem.RotStage(patient) switch
            {
                2 => "rotting-extremely-bloated-short",
                1 => "rotting-bloated-short",
                _ => "rotting-rotting-short"
            }));

        if (_unborgable.IsUnborgable(patient))
            alerts.AppendLine(Loc.GetString("health-analyzer-window-entity-unborgable-text-short"));

        // All alerts after this are only displayed if dead. Move this condition if this ever changes.
        if (!isDead)
            return alerts.ToString();

        if (_redshirt.IsRedshirt(patient))
            alerts.AppendLine(Loc.GetString("health-analyzer-window-entity-redshirt-text-short"));

        if (_uncloneable.IsUncloneable(patient))
            alerts.AppendLine(Loc.GetString("health-analyzer-window-entity-uncloneable-text-short"));
        return alerts.ToString();
    }
    #endregion
}
