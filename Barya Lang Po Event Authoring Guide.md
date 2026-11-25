# Barya Lang Po: Event Authoring Guide

**Version:** 1.0  
**Purpose:** Reference for designing, writing, implementing, and maintaining events in Barya Lang Po.

---

# 1. Understanding the Event System

## 1.1 What are events?

Events are the primary way the player encounters situations that require judgment and decision-making during the simulation.

The player assumes the role of a jeepney operator managing a small fleet of traditional jeepneys. They do not drive the vehicles themselves. Instead, they make decisions involving their drivers, vehicles, finances, cooperative obligations, and regulatory circumstances.

An event presents a situation, provides the player with choices, and applies consequences based on the selected choice.

Events should not simply function as random modifiers that add or subtract values. They should create situations in which the player must decide which problems to address, which risks to accept, and which obligations to prioritize.

The same event can have different implications depending on the current state of the operation.

For example, a driver requesting rest may seem manageable when the operation has sufficient Capital and the driver has reasonable Trust. The same request becomes more difficult when the vehicle is already losing money, the driver has low Trust, and the fleet is struggling to meet its obligations.

The event system should communicate these circumstances through its descriptions, choices, and consequences.

## 1.2 How the system works

The event system uses a catalog-based architecture.

All event content and scheduling information are stored in:

`Assets/Resources/Events/EventCatalog.json`

The catalog has two main sections:

- `Events`: Defines what happens, what the player reads, which choices are available, and what consequences those choices produce.
- `Schedules`: Defines when an event can appear, what conditions must be satisfied, and how likely it is to be selected.

The game uses three important components:

| Component | Responsibility |
|---|---|
| `EventContentCatalog` | Loads, validates, and constructs events from the JSON catalog. |
| `EventManager` | Determines event eligibility, selects scheduled events, evaluates follow-ups, and maintains event history. |
| `SimulationState` | Presents events, applies the selected consequences, records changes, and updates the simulation. |

The event flow is:

1. The EventManager checks whether a guaranteed event or a due follow-up is ready.
2. If neither is ready, it evaluates the eligible regular event schedules.
3. The scheduler selects a candidate based on its weight.
4. The EventContentCatalog constructs the event using its content definition.
5. The SimulationState queues and presents the event.
6. The player selects a choice.
7. The consequences are applied.
8. Any follow-ups associated with the selected choice are scheduled.
9. The simulation continues, and due follow-ups are evaluated against the operation's state at that later time.

This separation is important. **An event's content does not determine when it appears, and its schedule does not determine what its choices do.**

## 1.3 Events, schedules, and follow-ups

There are three ways an event can enter the simulation.

### Regular scheduled events

These appear when their scheduling requirements are satisfied and the scheduler selects them.

Examples:
- Driver Requests Rest
- Engine Roughness
- Mechanical Trouble
- LTFRB Checkpoint
- Passenger Complaint

### Guaranteed events

These are priority events intended to occur when their eligibility requirements are satisfied.

They are useful for campaign milestones that should not be left to random selection.

Examples:
- Modernization Notice
- Consolidation Follow-up

Guaranteed events are checked before regular weighted events. Their `BaseWeight` does not determine whether they are selected.

### Follow-up events

These appear as a result of a choice made in an earlier event.

A follow-up can be unconditional or dependent on the current state of the operation.

Examples:
- A driver returns after being allowed to rest.
- A mechanical warning develops into a more serious problem.
- A driver becomes dissatisfied after being asked to continue operating.
- A transport stoppage continues while the fleet remains suspended.

Follow-up events normally do not need schedules. They become available through another event's `FollowUps` list.

A follow-up inherits the original event's target. A vehicle-targeted chain remains associated with the same jeepney, while a global chain remains global.

---

# 2. Event Design Principles

Before writing JSON, decide what the event is supposed to accomplish.

Every event should have a reason to exist within the game's systems and narrative.

## 2.1 Events should create decisions, not just apply modifiers

Avoid designing an event whose choices amount to:

- Pay ₱500 and receive +5 Condition.
- Refuse and receive -5 Condition.

These consequences may be appropriate in certain situations, but they should arise from an understandable decision.

For example:

**Weak event concept:**

A jeepney has a mechanical problem. Pay ₱500 or lose 5 Condition.

**Improved event concept:**

The driver reports an unusual engine sound. The operator can arrange an inspection, which costs money and takes the jeepney off the road, or continue operating and risk further deterioration.

The second version gives the player more information and creates a meaningful trade-off.

## 2.2 Decisions should depend on context

There should not be one universally correct answer to every event.

The same mechanical issue should lead to different decisions depending on:

- Current Capital.
- Vehicle Condition.
- Driver Fatigue.
- Driver Trust.
- Maintenance tier.
- Current operating circumstances.
- Regulatory Pressure, when relevant.

An event should create a decision that the player must interpret using the available information.

## 2.3 Consequences should represent actual game mechanics

Do not invent financial penalties when an existing system already models the situation.

For example, when a vehicle is temporarily unavailable, it does not collect its Boundary remittance. This means missed income can be represented through Temporary Unavailability rather than an arbitrary Capital deduction.

Use direct Capital changes when there is an actual payment, expense, fine, contribution, or financial gain.

Use Condition changes when the vehicle physically deteriorates or improves.

Use Fatigue changes when a driver's physical workload or recovery changes.

Use Trust changes when the player's actions affect the relationship with a driver.

Use follow-ups when the consequences of a decision should become visible later.

Do not apply consequences simply to make a choice look impactful. Every consequence should have a reason.

## 2.4 Not every event needs a chain

Follow-ups are useful, but they should not be used automatically.

A one-stage event is appropriate when the situation and its consequences are already clear.

A chain is appropriate when:
- The result of a decision should become visible later.
- A situation can escalate or improve.
- The player's earlier decision changes what happens next.
- The outcome depends on a value that may change during simulation.

Most chains should contain two or three stages. Longer chains are possible, but should be reserved for situations that justify their complexity.

## 2.5 Give the player meaningful information

An event description should explain the situation without revealing the answer.

It should communicate:
- Who or what is involved.
- What happened.
- Why the situation matters.
- What the player needs to consider.

Avoid overly vague descriptions such as "Something is wrong with the vehicle."

Prefer descriptions such as:

"{DriverName} reports that {JeepneyName} has developed an uneven engine sound. The unit is still running, but the driver is concerned that the problem may worsen if it is ignored."

The description gives the player information without deciding for them.

## 2.6 Keep the player's role in mind

The player is an operator, not a driver, mechanic, regulator, or passenger.

Choices should reflect actions that an operator can reasonably take.

Appropriate choices include:
- Authorize repairs.
- Take a vehicle off the road.
- Hear a driver's concern.
- Approve a recovery period.
- Pay an outstanding obligation.
- Attend a cooperative meeting.
- Respond to a regulatory notice.

Avoid choices that make the player perform actions outside their role unless the game explicitly introduces that mechanic.

---

# 3. Technical Vocabulary and Naming Conventions

Use the following terms consistently in event writing, documentation, JSON, and discussions with other developers or AI assistants.

## 3.1 Core game values

| Term | Meaning |
|---|---|
| **Capital** | The shared money available to the operator. |
| **Condition** | The physical condition of a jeepney, represented by a value from 0 to 100. |
| **Fatigue** | The accumulated fatigue of an assigned driver, represented by a value from 0 to 100. |
| **Trust** | The driver's relationship and confidence in the operator, represented by a value from 0 to 100. |
| **Regulatory Pressure** | The campaign-level measure of regulatory exposure. It ranges from 0 to 100. |
| **Modernization Readiness** | The campaign-level measure of progress or readiness toward the modernization pathway. It ranges from 0 to 100. |
| **Boundary** | The agreed daily amount the driver remits to the operator. |
| **Boundary Remittance** | The amount actually received by the operator from the daily collection. |
| **Driver Surplus** | The portion of the driver's gross collection exceeding the Boundary. |
| **Boundary Shortfall** | The amount by which gross collection falls below the Boundary. |

Always capitalize Condition, Fatigue, Trust, Capital, Regulatory Pressure, and Modernization Readiness when referring to these specific game variables.

Do not use "Condition" to refer to a driver's health or general circumstances. Condition specifically means vehicle Condition.

Likewise, Fatigue and Trust refer to driver values, not generic narrative descriptions.

## 3.2 Vehicle and driver states

| Term | Meaning |
|---|---|
| **Operational** | A vehicle and its assigned driver can operate during the current simulation day. |
| **Temporary Unavailability** | A temporary interruption that prevents a vehicle from operating for a specified number of operating days. |
| **Permanent Loss** | A vehicle is permanently removed from the operation. |
| **Driver Resignation** | A driver leaves the operation. Under the current implementation, this also causes the associated jeepney to be permanently lost. |
| **Fleet Suspension** | A campaign-level interruption that prevents the entire fleet from operating. |

The current code distinguishes whether a vehicle can operate today from whether it can return to service.

- `CanOperateToday`: The vehicle and driver can operate right now.
- `CanReturnToService`: The vehicle remains a viable fleet unit, even if temporarily unavailable.

Do not treat Temporary Unavailability as Permanent Loss.

A temporarily unavailable vehicle remains part of the fleet and can still be managed during Planning.

## 3.3 Driver agreements

The game currently has three DriverAgreement values:

| Technical name | Display meaning |
|---|---|
| `PushCollections` | Prioritizes collections. |
| `Balanced` | Uses the normal operating arrangement. |
| `ProtectJeep` | Prioritizes vehicle preservation. |

These agreements affect income, Fatigue, and vehicle wear.

When writing an event, remember that the driver's current agreement can influence what happens during subsequent operating days.

Avoid assuming that all drivers receive the same daily Fatigue or cause the same amount of vehicle wear.

## 3.4 Event system terminology

| Term | Meaning |
|---|---|
| **Event Definition** | The JSON entry describing an event's title, description, choices, and content. |
| **Schedule Definition** | The JSON entry controlling when an event is eligible to appear. |
| **Choice** | One of the decisions presented to the player. |
| **Consequence** | A change to the game state resulting from a selected choice. |
| **Follow-up** | A later event scheduled because of a selected choice. |
| **Trigger Condition** | A requirement that must be satisfied before an event or follow-up can be selected. |
| **Target** | The jeepney and its assigned driver associated with a vehicle-targeted event. |
| **Vehicle Scope** | An event associated with a particular jeepney. |
| **Global Scope** | An event affecting or discussing the operation as a whole. |
| **Occurrence Group** | A shared identifier used by multiple schedules to share an occurrence cap. |
| **Base Weight** | The starting probability weight used by the regular event scheduler. |

---

# 4. The Event Catalog Structure

The catalog uses this general structure:

```json
{
  "SchemaVersion": 1,
  "Events": [],
  "Schedules": []
}
```

`SchemaVersion` should remain `1` unless the underlying C# data structures and catalog loader are deliberately updated.

Each event belongs under `Events`. Each scheduled event belongs under `Schedules`.

A follow-up-only event belongs under `Events`, but usually has no corresponding entry under `Schedules`.

## 4.1 Event definition fields

An event has the following fields:

| Field | Required? | Description |
|---|---|---|
| `Id` | Yes | Unique identifier for the event. |
| `Category` | Yes | Event category. |
| `Title` | Yes | Event heading displayed to the player. |
| `Description` | Yes | Situation presented to the player. |
| `Enabled` | No | Whether the event can be used. Defaults to true. |
| `ContentWeight` | No | Legacy content field. It is not currently used by the active scheduled-event selection process. Leave it at 1.0. |
| `Choices` | Yes | List of available player choices. |

### Event IDs

Use lowercase snake_case IDs.

Examples:

```text
driver_request_rest
engine_roughness
mechanical_trouble_critical
passenger_complaint
transport_strike_call
driver_return_from_rest
```

IDs must be unique.

Do not use a title as the event ID. Titles may change during writing, but event IDs should remain stable so that references to them do not break.

## 4.2 Event categories

The current supported categories are:

| Category | Intended content |
|---|---|
| `Operational` | Daily operations, traffic, interruptions, and general operating situations. |
| `Driver` | Driver wellbeing, requests, concerns, Fatigue, Trust, and resignation. |
| `Mechanical` | Vehicle Condition, maintenance, repairs, and breakdowns. |
| `Regulatory` | Checkpoints, inspections, enforcement, and regulatory matters. |
| `Financial` | Capital, expenses, debts, payments, and financing matters. |
| `Cooperative` | Cooperative membership, obligations, meetings, and support. |
| `Milestone` | Major campaign developments and scheduled progression events. |

The `Category` in an event definition should match the `Category` in its schedule.

Categories are also used by the EventManager for category-specific weighting.

## 4.3 Choice fields

Every choice has the following structure:

| Field | Required? | Description |
|---|---|---|
| `ChoiceId` | Strongly recommended | Unique identifier for the choice within its event. |
| `Text` | Yes | Button text shown to the player. |
| `Summary` | Yes | Brief description of what happened after choosing it. |
| `Consequences` | No | List of effects applied by the choice. |
| `FollowUpDelayDays` | When using follow-ups | Number of operating days before the follow-up becomes due. |
| `FollowUps` | No | Ordered list of possible follow-up branches. |

Use stable, descriptive ChoiceIds.

Examples:

```text
grant_rest
keep_operating
authorize_repairs
defer_repairs
accept_resignation
```

Although the catalog can generate a default ChoiceId when one is omitted, explicitly writing one is better for documentation and troubleshooting.

### Summary writing

A Summary should describe the outcome of the chosen action, preferably in past tense.

Good:

"You authorized repairs for the vehicle and took it off the road."

Less useful:

"The vehicle may have a problem."

The Summary is recorded in the simulation's event history and change log. It should describe what actually happened, not merely repeat the choice text.

---

# 5. Consequence Reference

A choice can contain one or more `EventConsequence` objects.

The current supported fields are listed below.

| Field | Effect | Scope |
|---|---|---|
| `CapitalChange` | Adds or subtracts Capital. | Campaign |
| `ConditionChange` | Increases or decreases vehicle Condition. | Target vehicle |
| `TrustChange` | Increases or decreases driver Trust. | Target driver |
| `FleetDriverTrustChange` | Changes Trust for all assigned, non-resigned drivers. | Fleet |
| `FatigueChange` | Increases or decreases driver Fatigue. | Target driver |
| `PermanentlyLoseVehicle` | Permanently removes the target vehicle from operation. | Target vehicle |
| `VehicleLossReason` | Identifies the reason for Permanent Loss. | Target vehicle |
| `DriverResigns` | Causes the assigned driver to resign and permanently removes the associated jeepney. | Target vehicle and driver |
| `TemporaryUnavailableDays` | Duration of Temporary Unavailability. | Target vehicle |
| `TemporaryUnavailableActivationDelayDays` | Delay before Temporary Unavailability begins. | Target vehicle |
| `TemporaryUnavailableReason` | Explanation shown for the interruption. | Target vehicle |
| `FleetSuspensionDays` | Suspends all fleet operations for a specified number of operating days. | Campaign |
| `FleetSuspensionReason` | Explanation for the Fleet Suspension. | Campaign |
| `RegulatoryPressureChange` | Increases or decreases Regulatory Pressure. | Campaign |
| `ModernizationReadinessChange` | Increases or decreases Modernization Readiness. | Campaign |

## 5.1 CapitalChange

Use this for actual financial transactions.

Examples:
- Repair payments.
- Fines.
- Inspection fees.
- Cooperative contributions.
- Financing costs.
- Refunds or financial assistance.

A negative number deducts Capital. A positive number adds Capital.

Example:

```json
{
  "CapitalChange": -500
}
```

Capital changes are applied directly. The event system does not automatically negotiate an alternative payment or prevent the cost from exceeding available Capital. Be careful when designing expenses.

## 5.2 ConditionChange

Changes the Condition of the target jeepney.

Example:

```json
{
  "ConditionChange": -10
}
```

Condition is clamped between 0 and 100.

If Condition reaches 0, the vehicle is permanently lost due to mechanical failure. The SimulationState records this loss through its mechanical-loss reporting pathway.

Avoid combining a Condition reduction that reaches zero with an additional `PermanentlyLoseVehicle` consequence unless there is a deliberate reason. Otherwise, the same loss may be reported twice.

## 5.3 TrustChange and FatigueChange

These apply to the assigned driver of the target jeepney.

Examples:

```json
{
  "TrustChange": 5,
  "FatigueChange": -20
}
```

Both values are clamped between 0 and 100.

Use TrustChange when an action affects the player's relationship with a driver.

Use FatigueChange when an action changes the driver's physical workload or recovery.

Do not treat the two values as interchangeable.

## 5.4 FleetDriverTrustChange

This applies the same Trust change to all assigned, non-resigned drivers in the fleet.

Example:

```json
{
  "FleetDriverTrustChange": 5
}
```

This is useful for global situations such as a transport stoppage or a fleet-wide policy decision.

It is different from `TrustChange`, which affects only the driver assigned to the target jeepney.

## 5.5 Permanent Loss and Driver Resignation

Permanent vehicle loss:

```json
{
  "PermanentlyLoseVehicle": true,
  "VehicleLossReason": 1
}
```

The supported numeric VehicleLossReason values are:

| Value | Meaning |
|---:|---|
| 0 | None |
| 1 | Mechanical |
| 2 | Driver |
| 3 | Regulatory |

Driver resignation:

```json
{
  "DriverResigns": true
}
```

Under the current design, DriverResigns also permanently removes the associated jeepney from the fleet.

Driver resignation should be treated as a major consequence. Do not use it as an ordinary penalty for a single minor disagreement.

## 5.6 Temporary Unavailability

Temporary Unavailability represents an interruption that does not permanently remove the jeepney from the fleet.

Example:

```json
{
  "TemporaryUnavailableDays": 2,
  "TemporaryUnavailableActivationDelayDays": 1,
  "TemporaryUnavailableReason": "Driver recovery"
}
```

The fields have different responsibilities:

- `TemporaryUnavailableDays`: How many operating days the jeepney remains unavailable.
- `TemporaryUnavailableActivationDelayDays`: When the unavailability begins.
- `TemporaryUnavailableReason`: Why the vehicle is unavailable.

The current activation-delay behavior is:

| Activation delay | Meaning |
|---:|---|
| 0 | Immediately unavailable. |
| 1 | Becomes unavailable on the next operating day. |
| 2 | Becomes unavailable two operating days later. |

Use immediate unavailability for situations such as a mechanical breakdown or a repair that requires the vehicle to be taken off the road immediately.

Use next-day unavailability when the current operating day should be completed, such as when a driver requests rest for the following day.

**This activation-delay field was added after the November 6 scripts archive.** The current `EventConsequence` class and `EventContentCatalog` consequence-copying code must both contain and copy this field. Otherwise, a value entered in JSON will not reach the SimulationState.

### Calculating the follow-up delay for rest

When a follow-up should appear after Temporary Unavailability has finished, use this rule:

`FollowUpDelayDays = TemporaryUnavailableActivationDelayDays + TemporaryUnavailableDays`

Examples:

| Activation delay | Unavailable days | Follow-up delay |
|---:|---:|---:|
| 0 | 1 | 1 |
| 1 | 1 | 2 |
| 1 | 2 | 3 |
| 2 | 2 | 4 |

This assumes the follow-up is intended to appear once the full unavailable period has been completed.

`TemporaryUnavailableActivationDelayDays` and `FollowUpDelayDays` are separate systems. Do not confuse them.

## 5.7 Fleet Suspension

Fleet Suspension prevents the entire fleet from operating.

Example:

```json
{
  "FleetSuspensionDays": 2,
  "FleetSuspensionReason": "Transport strike"
}
```

This is campaign-level, not vehicle-level.

Overlapping suspensions use the longer remaining duration rather than stacking additively.

Use Fleet Suspension only for events that genuinely prevent all fleet operations.

## 5.8 Regulatory Pressure and Modernization Readiness

Examples:

```json
{
  "RegulatoryPressureChange": 5,
  "ModernizationReadinessChange": 3
}
```

Both values are clamped between 0 and 100.

Reaching the Regulatory Pressure failure threshold triggers the campaign's regulatory failure flag.

Modernization Readiness should reflect meaningful steps toward modernization, not simply reward every cooperative action.

---

# 6. Follow-up Events and Event Chains

Follow-ups are one of the most useful parts of the current event system.

They let the game remember earlier decisions and show their consequences later.

## 6.1 Basic follow-up

A choice can schedule a single unconditional follow-up:

```json
{
  "FollowUpDelayDays": 1,
  "FollowUps": [
    {
      "EventId": "driver_return_from_rest",
      "Conditions": []
    }
  ]
}
```

An empty Conditions list means that the branch is unconditional.

## 6.2 Conditional follow-ups

A choice may have multiple possible follow-ups.

Example:

```json
{
  "FollowUpDelayDays": 1,
  "FollowUps": [
    {
      "EventId": "driver_attrition_resignation",
      "Conditions": [
        {
          "Property": "DriverFatigue",
          "Operator": "GreaterThanOrEqual",
          "Value": 90
        },
        {
          "Property": "DriverTrust",
          "Operator": "LessThanOrEqual",
          "Value": 10
        }
      ]
    },
    {
      "EventId": "driver_attrition_fatigue",
      "Conditions": [
        {
          "Property": "DriverFatigue",
          "Operator": "GreaterThanOrEqual",
          "Value": 90
        },
        {
          "Property": "DriverTrust",
          "Operator": "GreaterThan",
          "Value": 10
        }
      ]
    },
    {
      "EventId": "driver_drowsiness",
      "Conditions": [
        {
          "Property": "DriverFatigue",
          "Operator": "GreaterThanOrEqual",
          "Value": 80
        },
        {
          "Property": "DriverFatigue",
          "Operator": "LessThan",
          "Value": 90
        }
      ]
    },
    {
      "EventId": "driver_concern",
      "Conditions": []
    }
  ]
}
```

The system evaluates branches in the order they appear.

**The first branch whose conditions are all satisfied is selected.**

Conditions within a single branch use AND logic. Every listed condition must be true.

An empty Conditions list is an unconditional fallback. It must always be the final branch.

If no branch matches, the follow-up group is discarded.

## 6.3 When are conditions evaluated?

Follow-up conditions are evaluated when the follow-up becomes due, not when the original choice is made.

This is important.

Suppose the player refuses a driver's request for rest. The choice increases Fatigue and lowers Trust.

The driver then completes another operating day. Their Fatigue increases again through normal simulation.

When the follow-up becomes due, the EventManager checks the driver's current Fatigue and Trust. It may select a different branch than the one that would have been selected immediately after the player's choice.

This is how chains can represent escalation and delayed consequences.

## 6.4 Follow-up timing

`FollowUpDelayDays` uses operating days.

The minimum valid delay is one operating day.

Follow-ups use absolute operating-day tracking, so they can remain scheduled across weekly transitions.

The system schedules follow-ups only from the choice the player actually selected. Unselected choices do not schedule their follow-ups.

## 6.5 Target inheritance

A vehicle-targeted event's follow-ups remain attached to the same jeepney.

This is useful for consequences involving:
- A vehicle that becomes temporarily unavailable.
- A driver who resigns.
- A vehicle that is permanently lost.
- A vehicle whose Condition changes over time.

The follow-up can still occur even if its target is temporarily unavailable, permanently lost, or its driver has resigned, provided that the target jeepney still exists in the fleet.

If the target jeepney cannot be found, the follow-up is discarded.

Global events have no target jeepney. Their follow-ups remain global.

## 6.6 Follow-up limits

The runtime includes safeguards:

- Maximum 12 follow-ups per choice.
- Maximum event-chain depth of 12.
- Maximum 100 pending follow-up groups.

These limits prevent runaway chains and excessive queued content.

Do not design chains that require very deep recursion to communicate a relatively simple situation.

## 6.7 Legacy FollowUpEventId

The older single-follow-up field remains supported:

```json
{
  "FollowUpEventId": "some_followup",
  "FollowUpDelayDays": 1
}
```

However, new content should use `FollowUps`.

Do not populate both formats for the same choice. When a non-empty `FollowUps` list exists, the newer conditional format takes priority.

---

# 7. Supported Trigger Condition Properties

The scheduler and follow-up evaluator support the following numeric properties.

Property names are case-sensitive in the current implementation. Use them exactly as written.

## 7.1 Vehicle-targeted properties

| Property | Meaning | Typical use |
|---|---|---|
| `DriverFatigue` | Current Fatigue of the target's assigned driver. | Fatigue-related events. |
| `DriverTrust` | Current Trust of the target's assigned driver. | Driver relationship events. |
| `VehicleCondition` | Current Condition of the target jeepney. | Mechanical events. |
| `DriverPresent` | 1 if a driver is assigned, otherwise 0. | Missing-driver branches. |
| `DriverResigned` | 1 if the assigned driver resigned, otherwise 0. | Resignation follow-ups. |
| `DriverAvailable` | 1 if the assigned driver is available and has not resigned, otherwise 0. | Driver availability branches. |
| `VehiclePermanentlyLost` | 1 if the vehicle has been permanently lost, otherwise 0. | Breakdown and loss follow-ups. |
| `VehicleTemporarilyUnavailable` | 1 if the vehicle is temporarily unavailable, otherwise 0. | Repair and recovery follow-ups. |

These properties require a vehicle target.

## 7.2 Campaign-level properties

| Property | Meaning | Typical use |
|---|---|---|
| `RegulatoryPressure` | Current Regulatory Pressure. | Enforcement and inspection events. |
| `ModernizationReadiness` | Current Modernization Readiness. | Cooperative and modernization events. |
| `Capital` | Current shared Capital. | Financial events. |
| `CurrentWeek` | Current campaign week. | Milestones and week-specific events. |
| `FleetSuspensionDaysRemaining` | Remaining days of Fleet Suspension. | Fleet-wide disruption chains. |
| `AverageDriverTrust` | Average Trust of assigned, non-resigned drivers. | Global driver-relationship events. |

`AverageDriverTrust` includes assigned, non-resigned drivers even when their vehicles are temporarily unavailable.

These properties can be used by Global schedules and Global follow-ups.

Global conditions must use campaign-level properties. They cannot inspect a particular driver's Fatigue or a particular vehicle's Condition.

## 7.3 Supported comparison operators

Use only these operators:

| Operator | Meaning | Example |
|---|---|---|
| `GreaterThan` | Greater than | Fatigue > 80 |
| `GreaterThanOrEqual` | Greater than or equal to | Fatigue >= 80 |
| `LessThan` | Less than | Condition < 40 |
| `LessThanOrEqual` | Less than or equal to | Condition <= 40 |
| `Equal` | Equal to | CurrentWeek = 2 |
| `NotEqual` | Not equal to | DriverResigned != 1 |

Do not write symbolic operators such as `>=` or `!=` in the JSON Operator field.

---

# 8. Scheduling Events

An event needs a Schedule Definition if it should appear through regular scheduling or as a guaranteed milestone.

Follow-up-only events do not need schedules.

## 8.1 Schedule fields

| Field | Description |
|---|---|
| `EventId` | ID of the event content to schedule. |
| `Category` | Category of the scheduled event. Should match the event definition. |
| `TargetScope` | Either `Vehicle` or `Global`. |
| `MinimumWeek` | Earliest campaign week in which it can appear. |
| `MaximumWeek` | Latest campaign week in which it can appear. |
| `MinimumRegulatoryPressure` | Minimum Regulatory Pressure required. |
| `MaximumRegulatoryPressure` | Maximum Regulatory Pressure allowed. |
| `IndependentOnly` | Restricts the event to independent operators. |
| `CooperativeOnly` | Restricts the event to cooperative members. |
| `Guaranteed` | Determines whether the event is a guaranteed priority event. |
| `MaximumOccurrencesPerWeek` | Maximum number of occurrences within the relevant weekly counting scope. |
| `OccurrenceGroup` | Optional shared cap identifier. |
| `BaseWeight` | Starting weight for regular event selection. |
| `TriggerConditions` | Additional eligibility requirements. |
| `WeightProperty` | Optional property used to scale the event weight. |
| `WeightMinimumValue` | Lower endpoint of the weighting property. |
| `WeightMaximumValue` | Upper endpoint of the weighting property. |
| `WeightAtMinimum` | Weight multiplier at the lower endpoint. |
| `WeightAtMaximum` | Weight multiplier at the upper endpoint. |

Week and Regulatory Pressure ranges are inclusive.

The current campaign lasts six weeks, so normal schedules should use week values from 1 to 6.

## 8.2 Vehicle and Global scope

`TargetScope` belongs to the Schedule Definition, not the Event Definition.

### Vehicle

```json
"TargetScope": "Vehicle"
```

The scheduler evaluates the event against eligible jeepneys.

A vehicle-targeted event can use Driver and Vehicle properties and consequences.

The same schedule is evaluated independently for each eligible vehicle.

### Global

```json
"TargetScope": "Global"
```

The event has no target jeepney and applies to the operation as a whole.

Global events are appropriate for:
- Transport stoppages.
- Cooperative meetings.
- Campaign-level announcements.
- Fleet-wide disruptions.
- General modernization developments.

Global events should avoid vehicle-specific tokens and consequences.

A Global event cannot use:
- `ConditionChange`
- `TrustChange`
- `FatigueChange`
- `PermanentlyLoseVehicle`
- `DriverResigns`
- `TemporaryUnavailableDays`

It can use campaign-level effects such as CapitalChange, FleetDriverTrustChange, FleetSuspensionDays, RegulatoryPressureChange, and ModernizationReadinessChange.

## 8.3 BaseWeight

BaseWeight is the starting weight used when the EventManager chooses among eligible regular events.

It is not a percentage.

For example:

```json
"BaseWeight": 1.0
```

A candidate with weight 2.0 is twice as likely to be selected as an otherwise comparable candidate with weight 1.0, assuming both are eligible and no other weighting differences apply.

A BaseWeight of 0 prevents a regular event from becoming a weighted candidate.

BaseWeight does not control guaranteed events.

## 8.4 Category-based weight adjustments

The current EventManager applies additional weighting to certain categories.

- Regulatory events become more likely as Regulatory Pressure increases. The multiplier ranges from approximately 1x at Pressure 0 to 3x at Pressure 100.
- Mechanical events receive a multiplier based on the target jeepney's Maintenance Tier:
  - Minimal: 2.5x
  - Basic: 1.75x
  - Standard: 1x
  - Preventative: 0.5x

These multipliers are applied in addition to BaseWeight and any configured WeightProperty multiplier.

## 8.5 WeightProperty

WeightProperty allows an event's weight to change with a numeric game value.

Example:

```json
{
  "WeightProperty": "DriverFatigue",
  "WeightMinimumValue": 55,
  "WeightMaximumValue": 80,
  "WeightAtMinimum": 0.8,
  "WeightAtMaximum": 1.5
}
```

This means:
- At Fatigue 55, the multiplier is 0.8.
- At Fatigue 80, the multiplier is 1.5.
- Values between them are interpolated.
- Values outside the range use the nearest endpoint.

The resulting multiplier is multiplied by the event's normal weight.

Use this to make events increasingly likely as a relevant condition worsens.

## 8.6 MaximumOccurrencesPerWeek

This limits how many times an event can be selected within its counting scope.

For Vehicle-targeted events, the count is tracked per vehicle.

For Global events, the count is tracked campaign-wide.

A vehicle-targeted event with a maximum of 1 can still appear once for each eligible jeepney during the same week, assuming other limits allow it.

## 8.7 OccurrenceGroup

OccurrenceGroup allows separate schedules to share an occurrence cap.

For example, the moderate and critical Mechanical Trouble events can use:

```json
"OccurrenceGroup": "mechanical_trouble"
```

This prevents the two variants from having entirely separate weekly occurrence counts for the same vehicle.

When multiple schedules share an OccurrenceGroup, use the same MaximumOccurrencesPerWeek value across those schedules.

Without an OccurrenceGroup, an event uses its own EventId for occurrence tracking.

## 8.8 Guaranteed events

Use:

```json
"Guaranteed": true
```

for milestones that should appear as soon as their eligibility requirements are satisfied.

Guaranteed events are checked before due follow-ups and regular events.

They are recorded once per event ID per campaign week.

Do not use Guaranteed merely to make a regular event more likely. Use BaseWeight for regular event weighting.

## 8.9 Event limits imposed by SimulationState

The SimulationState also maintains its own weekly and daily event targets.

These are separate from each schedule's MaximumOccurrencesPerWeek.

Guaranteed events and due follow-ups are checked before the ordinary scheduling limits. They can therefore be queued even when the ordinary limits have already been reached.

All queued events still increment the simulation's event counters.

---

# 9. Step-by-Step Event Authoring Workflow

Use this sequence for every new event.

## Step 1: Define the situation

Write a short explanation of what is happening.

Answer:
- Who is involved?
- Which vehicle or part of the operation is affected?
- What caused the situation?
- Why does the operator need to make a decision?

Do this in plain language before writing JSON.

## Step 2: Define the event's purpose

Decide which existing game system the event should engage.

Examples:
- Driver wellbeing: Fatigue and Trust.
- Mechanical trouble: Condition and maintenance.
- Operational disruption: Capital and missed Boundary Remittance.
- Regulatory concern: Regulatory Pressure.
- Cooperative development: Modernization Readiness and Capital.

Avoid introducing consequences that are unrelated to the event's purpose.

## Step 3: Choose the target scope

Decide whether the event is:

- Vehicle-targeted: associated with one jeepney and its assigned driver.
- Global: associated with the entire operation.

This determines which Trigger Condition properties and Consequence fields can be used.

## Step 4: Decide when it should appear

Choose whether the event is:

- Regularly scheduled.
- Guaranteed.
- Follow-up-only.

For a regular event, decide:
- Week range.
- Regulatory Pressure range.
- Independent or cooperative restrictions.
- TriggerConditions.
- BaseWeight.
- MaximumOccurrencesPerWeek.
- Optional WeightProperty.

For a follow-up-only event, its availability should come from another event's FollowUps list.

## Step 5: Design the choices

Each choice should represent a plausible action available to the operator.

For each choice, identify:
- Immediate benefit.
- Immediate cost.
- Risk accepted.
- Effect on the relevant game values.
- Whether a later consequence should occur.

Do not create a choice that is simply a better version of another unless there is a meaningful trade-off.

## Step 6: Select the consequences

Use existing `EventConsequence` fields.

Ask:
- Is money actually being spent or received?
- Should Condition change?
- Does Fatigue increase or decrease?
- Should Trust change?
- Is the vehicle going to be temporarily unavailable?
- Does the entire fleet stop operating?
- Is this a campaign-level change?
- Does the choice warrant permanent loss?

Prefer consequences that emerge naturally from the simulation over artificial penalties.

## Step 7: Decide whether to use a follow-up

Use a follow-up when the player should see the result of their decision later.

Determine:
- How many operating days should pass?
- Should the follow-up always happen?
- Does the outcome depend on current Condition, Fatigue, Trust, or another property?
- What happens if none of the expected conditions are satisfied?

Always include an unconditional fallback branch when the possible outcomes need to be exhaustive.

## Step 8: Write the event content

Use these conventions:

- Title: Short and descriptive.
- Description: Explain the situation clearly.
- Choice Text: Concise action-oriented text.
- Summary: Describe what happened after selection.
- Follow-up Description: Explain the development since the earlier decision.

Use `{DriverName}` and `{JeepneyName}` where appropriate.

## Step 9: Add the JSON definitions

Add the content under `Events`.

Add a schedule under `Schedules` only if the event should be independently scheduled.

Check that every follow-up EventId refers to an existing, enabled event.

## Step 10: Validate and playtest

After modifying the JSON:

1. Confirm the JSON is valid.
2. Check that all IDs are unique.
3. Check that all categories and TargetScope values are valid.
4. Check that every schedule references an existing event.
5. Check that every follow-up references an existing, enabled event.
6. Check that all condition properties and operators use their exact supported names.
7. Check that fallback branches are last.
8. Check that the chain does not create an unintended loop.
9. Test each choice in Unity.
10. Confirm both the narrative and the actual game-state changes match the design.

---

# 10. Worked Example: Driver Requests Rest

This section demonstrates the process using one of the game's existing event concepts.

## 10.1 Establish the design concept

**Event:** Driver Requests Rest

**Purpose:** Give the player an opportunity to respond to early signs of driver fatigue before the situation becomes severe.

**Affected system:** Driver Fatigue and Trust, plus vehicle Temporary Unavailability.

**Target:** One jeepney and its assigned driver.

**Trigger:** Driver Fatigue is at least 55 but below 80.

**Category:** Driver

**TargetScope:** Vehicle

The event should appear before the driver reaches the more severe Drowsiness stage.

## 10.2 Design the choices in plain language

### Choice A: Grant rest

The operator allows the driver to rest on the next operating day.

Expected effects:
- The jeepney is temporarily unavailable for one operating day.
- The vehicle remains able to return to service.
- Fatigue decreases by 20.
- Trust increases by 5.
- The vehicle misses one Boundary Remittance.
- A return event appears after the rest period.

### Choice B: Ask the driver to continue

The operator asks the driver to finish operating.

Expected effects:
- Fatigue increases by 8.
- Trust decreases by 5.
- The driver continues through the current operating day.
- On the following day, the game checks whether the situation escalated.

Possible follow-ups:
- Driver Resignation if Fatigue is at least 90 and Trust is 10 or lower.
- Driver Fatigue Buildup if Fatigue is at least 90 and Trust is above 10.
- Driver Drowsiness if Fatigue is at least 80 but below 90.
- Driver Concern as the fallback.

The follow-up is evaluated after the normal operating-day simulation has updated the driver's Fatigue.

## 10.3 Write the event definition

```json
{
  "Id": "driver_request_rest",
  "Category": "Driver",
  "Title": "A Driver Asks for Rest",
  "Description": "{DriverName} has been feeling the strain of recent operating days and asks to be taken off the route for the rest of today's operations. If you grant the request, {JeepneyName} will miss its next operating day's Boundary collection.",
  "Enabled": true,
  "ContentWeight": 1.0,
  "Choices": [
    {
      "ChoiceId": "grant_rest",
      "Text": "Give Them a Day to Rest",
      "Summary": "You approved a day of rest for {DriverName}. {JeepneyName} will be unavailable during the next operating day.",
      "Consequences": [
        {
          "TemporaryUnavailableDays": 1,
          "TemporaryUnavailableActivationDelayDays": 1,
          "TemporaryUnavailableReason": "Driver rest",
          "FatigueChange": -20,
          "TrustChange": 5
        }
      ],
      "FollowUpDelayDays": 2,
      "FollowUps": [
        {
          "EventId": "driver_return_from_rest",
          "Conditions": []
        }
      ]
    },
    {
      "ChoiceId": "ask_continue",
      "Text": "Ask Them to Finish the Day",
      "Summary": "You asked {DriverName} to continue operating despite their request for rest.",
      "Consequences": [
        {
          "FatigueChange": 8,
          "TrustChange": -5
        }
      ],
      "FollowUpDelayDays": 1,
      "FollowUps": [
        {
          "EventId": "driver_attrition_resignation",
          "Conditions": [
            {
              "Property": "DriverFatigue",
              "Operator": "GreaterThanOrEqual",
              "Value": 90
            },
            {
              "Property": "DriverTrust",
              "Operator": "LessThanOrEqual",
              "Value": 10
            }
          ]
        },
        {
          "EventId": "driver_attrition_fatigue",
          "Conditions": [
            {
              "Property": "DriverFatigue",
              "Operator": "GreaterThanOrEqual",
              "Value": 90
            },
            {
              "Property": "DriverTrust",
              "Operator": "GreaterThan",
              "Value": 10
            }
          ]
        },
        {
          "EventId": "driver_drowsiness",
          "Conditions": [
            {
              "Property": "DriverFatigue",
              "Operator": "GreaterThanOrEqual",
              "Value": 80
            },
            {
              "Property": "DriverFatigue",
              "Operator": "LessThan",
              "Value": 90
            }
          ]
        },
        {
          "EventId": "driver_concern",
          "Conditions": []
        }
      ]
    }
  ]
}
```

The event definition contains no scheduling information. That is added separately.

## 10.4 Add the schedule

```json
{
  "EventId": "driver_request_rest",
  "Category": "Driver",
  "TargetScope": "Vehicle",
  "MinimumWeek": 1,
  "MaximumWeek": 6,
  "MinimumRegulatoryPressure": 0,
  "MaximumRegulatoryPressure": 100,
  "IndependentOnly": false,
  "CooperativeOnly": false,
  "Guaranteed": false,
  "MaximumOccurrencesPerWeek": 1,
  "BaseWeight": 1.0,
  "TriggerConditions": [
    {
      "Property": "DriverFatigue",
      "Operator": "GreaterThanOrEqual",
      "Value": 55
    },
    {
      "Property": "DriverFatigue",
      "Operator": "LessThan",
      "Value": 80
    }
  ],
  "WeightProperty": "DriverFatigue",
  "WeightMinimumValue": 55,
  "WeightMaximumValue": 80,
  "WeightAtMinimum": 0.8,
  "WeightAtMaximum": 1.5
}
```

This schedule ensures the event is only eligible when the assigned driver's Fatigue is between 55 and below 80.

The WeightProperty makes the event more likely as Fatigue approaches 80.

The event can occur at most once per week per vehicle.

## 10.5 Add the follow-up-only definition

The return event must exist under `Events`, but it does not need a schedule.

```json
{
  "Id": "driver_return_from_rest",
  "Category": "Driver",
  "Title": "Back on the Road",
  "Description": "After the agreed period away, {DriverName} has returned to {JeepneyName}. The break has eased the immediate Fatigue, but the working relationship still depends on how the operation is managed.",
  "Enabled": true,
  "ContentWeight": 1.0,
  "Choices": [
    {
      "ChoiceId": "check_in",
      "Text": "Check In with the Driver",
      "Summary": "You checked in with {DriverName} before returning to the usual routine.",
      "Consequences": [
        {
          "TrustChange": 3
        }
      ]
    },
    {
      "ChoiceId": "resume_routine",
      "Text": "Return to the Usual Routine",
      "Summary": "{DriverName} returned to the usual operating routine.",
      "Consequences": []
    }
  ]
}
```

## 10.6 Verify the timing

Suppose the player resolves the event on Day 1.

| Day | What happens |
|---|---|
| Day 1 | Driver Requests Rest appears. The player approves rest. The jeepney remains operational for the rest of Day 1. |
| Day 2 | Temporary Unavailability begins. The jeepney misses its Boundary Remittance. |
| Day 3 | The rest period is complete. Back on the Road becomes due. |

This timeline is why the FollowUpDelayDays is 2 rather than 1.

The follow-up event should not appear before the full rest period is finished.

## 10.7 Test the event

Test both choices.

**Grant rest:**
- Confirm the jeepney operates on the event day.
- Confirm it is marked unavailable on the next operating day.
- Confirm it misses exactly one Boundary Remittance.
- Confirm Fatigue decreases by 20 and Trust increases by 5.
- Confirm Back on the Road appears on the correct day.

**Ask the driver to continue:**
- Confirm Fatigue increases by 8 and Trust decreases by 5.
- Confirm the driver completes the current operating day.
- Confirm the next day's follow-up branch matches the driver's updated Fatigue and Trust.
- Confirm only one branch appears.

---

# 11. Reusable Templates

Use these templates when proposing new events.

## 11.1 Plain-language event design template

Complete this before creating JSON.

```text
EVENT DESIGN BRIEF

Event Name:
Event ID:
Category:

1. PURPOSE
What gameplay situation does this event address?

2. CONTEXT
Who or what is involved?
What happened?
Why does the operator need to respond?

3. TARGET
Vehicle or Global?
If Vehicle, which driver/vehicle state is relevant?

4. ELIGIBILITY
When should this event appear?
Which week?
Which game values?
What conditions must be true?

5. CHOICES
Choice A:
- What does the player do?
- What does this cost?
- What does it improve?
- What risk does it accept?

Choice B:
- What does the player do?
- What does this cost?
- What does it improve?
- What risk does it accept?

6. CONSEQUENCES
Which existing game values change?
Does the vehicle become unavailable?
Does the entire fleet become suspended?
Is permanent loss possible?

7. FOLLOW-UPS
Does the choice schedule a later event?
How many operating days later?
What conditions determine the result?
What is the fallback branch?

8. RESOLUTION
When is the situation considered resolved?
What should the player understand after the event chain?
```

## 11.2 Event definition template

```json
{
  "Id": "replace_with_event_id",
  "Category": "Driver",
  "Title": "Event Title",
  "Description": "Describe the situation using clear language and supported tokens.",
  "Enabled": true,
  "ContentWeight": 1.0,
  "Choices": [
    {
      "ChoiceId": "choice_one",
      "Text": "First Choice",
      "Summary": "Describe what happened after the player selected this choice.",
      "Consequences": [],
      "FollowUpDelayDays": 1,
      "FollowUps": [
        {
          "EventId": "followup_event_id",
          "Conditions": []
        }
      ]
    },
    {
      "ChoiceId": "choice_two",
      "Text": "Second Choice",
      "Summary": "Describe what happened after the player selected this choice.",
      "Consequences": []
    }
  ]
}
```

Remove FollowUpDelayDays and FollowUps when the choice does not schedule a follow-up.

## 11.3 Schedule definition template

```json
{
  "EventId": "replace_with_event_id",
  "Category": "Driver",
  "TargetScope": "Vehicle",
  "MinimumWeek": 1,
  "MaximumWeek": 6,
  "MinimumRegulatoryPressure": 0,
  "MaximumRegulatoryPressure": 100,
  "IndependentOnly": false,
  "CooperativeOnly": false,
  "Guaranteed": false,
  "MaximumOccurrencesPerWeek": 1,
  "BaseWeight": 1.0,
  "TriggerConditions": []
}
```

Add WeightProperty fields only when the event's likelihood should change with a particular game value.

## 11.4 Follow-up-only event template

```json
{
  "Id": "replace_with_followup_id",
  "Category": "Driver",
  "Title": "Follow-up Title",
  "Description": "Describe what has happened since the earlier decision.",
  "Enabled": true,
  "ContentWeight": 1.0,
  "Choices": [
    {
      "ChoiceId": "acknowledge_result",
      "Text": "Acknowledge the Result",
      "Summary": "Describe the resolution.",
      "Consequences": []
    }
  ]
}
```

Do not create a schedule for this event unless it should also be independently eligible to appear.

---

# 12. Authoring Rules for Humans and AI Assistants

Anyone creating or modifying event content should follow these rules.

1. **Use the existing systems first.** Do not introduce new mechanics or consequence fields when existing systems can represent the situation.
2. **Do not invent unsupported condition properties.** Use only the properties listed in this guide unless the EventManager and EventContentCatalog are deliberately updated.
3. **Do not invent unsupported consequences.** Only use fields defined in `EventConsequence`.
4. **Do not confuse Vehicle and Global scope.** Global events have no target jeepney and cannot apply vehicle-specific consequences.
5. **Use exact technical names.** `DriverFatigue` is valid. `FatigueLevel` is not. `VehicleCondition` is valid. `JeepneyCondition` is not.
6. **Use exact operators.** Do not write symbolic comparison operators.
7. **Use `FollowUps` for new chains.** Do not build new content around the legacy single-follow-up field.
8. **Keep fallback branches last.** An empty Conditions list matches unconditionally.
9. **Check event references.** Every referenced EventId must exist and be enabled.
10. **Avoid circular chains.** An event should not create an endless sequence of itself or another event.
11. **Keep financial values grounded.** Every CapitalChange should represent a recognizable expense or gain.
12. **Avoid arbitrary lost-income penalties.** Use actual Temporary Unavailability when the vehicle misses operating days.
13. **Respect the player's role.** The operator makes management decisions, not direct driving or repair actions.
14. **Do not assume all choices are equally viable.** Some decisions should be costly or undesirable, but their consequences must make sense.
15. **Do not assume one choice is always best.** The player's current Capital, Condition, Fatigue, Trust, and campaign circumstances should influence the decision.
16. **Keep chains purposeful.** Every follow-up should reveal new information, resolve an earlier situation, or make a previous decision matter.
17. **Use one clear fallback.** If there are multiple conditional outcomes, ensure the branches cover the plausible state space.
18. **Keep IDs stable.** Changing a title is usually harmless. Changing an ID can break references from other events.
19. **Keep category values consistent.** The Event Definition and Schedule Definition should use matching categories.
20. **Test every choice.** Do not assume that a valid JSON file means the event behaves correctly in simulation.

## 12.1 JSON formatting requirements

The catalog is read through Unity's `JsonUtility`.

Therefore:
- Use double quotes around keys and string values.
- Use valid JSON syntax.
- Do not use comments inside the JSON.
- Do not leave trailing commas.
- Use numeric values for numeric fields.
- Use `true` or `false` for boolean fields.
- Use `[]` for an empty list.
- Do not add unsupported properties and assume the game will use them.

The catalog validator checks for many structural errors, but it does not replace playtesting or design review.

## 12.2 Validation behavior

The catalog performs validation when loaded.

It checks matters such as:
- Missing or duplicate event IDs.
- Missing titles.
- Missing choices.
- Invalid categories.
- Invalid schedule ranges.
- Invalid TargetScope values.
- Unsupported condition properties.
- Invalid comparison operators.
- Duplicate ChoiceIds.
- Missing or disabled follow-up references.
- Invalid follow-up delays.
- Fallback branches placed before the end of a branch list.
- Circular follow-up references.

Invalid follow-up references and circular links may be removed from the runtime catalog. A catalog that fails registration checks is considered invalid.

An unused event definition may still load successfully, but the catalog can warn that it is unreachable from a schedule or another event's follow-ups.

Do not ignore these warnings without checking them.

---

# 13. Final Design Checklist

Before considering an event complete, answer these questions.

### Narrative
- Is the situation understandable?
- Does it make sense in the world of Barya Lang Po?
- Does it reflect the player's role as an operator?
- Is the description informative without revealing the correct decision?

### Gameplay
- Does the event engage an existing game system?
- Are the choices meaningfully different?
- Are the consequences appropriate?
- Is there a real trade-off?
- Does the event depend on current game context when appropriate?

### Scheduling
- Is the event scheduled correctly?
- Are its week and Regulatory Pressure ranges appropriate?
- Is its TargetScope correct?
- Are its conditions supported?
- Are its weight settings sensible?
- Is its occurrence limit appropriate?

### Follow-ups
- Are follow-ups necessary?
- Are their delays correct?
- Are conditions evaluated at the intended time?
- Are branches ordered correctly?
- Is there a fallback?
- Does the chain eventually resolve?

### Technical
- Are all IDs valid and unique?
- Are all references valid?
- Are all fields supported?
- Is the JSON valid?
- Has every choice been tested in Unity?

---

# 14. Core Authoring Philosophy

The event system exists to make the operation feel like a collection of interdependent responsibilities rather than a collection of unrelated numerical problems.

A driver who needs rest affects the operator's income and the vehicle's availability.

A vehicle that is neglected may require a more expensive repair later.

A regulatory encounter may become more serious depending on the operator's previous decisions.

A cooperative obligation may improve the operation's long-term position while placing immediate pressure on Capital.

A good event connects these systems in a way the player can understand.

**The central question behind event design should be:**

*Given the condition of the operation right now, what difficult decision does the operator have to make, and how might that decision affect the days that follow?*

If an event cannot answer that question, it may not need to exist.