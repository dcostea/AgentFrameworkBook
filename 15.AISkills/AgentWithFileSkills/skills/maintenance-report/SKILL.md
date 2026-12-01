---
name: maintenance-report
description: Create a structured maintenance or pre-drive inspection report for Robby from supplied battery or sensor observations. Use when asked to turn inspection notes into a report with findings, missing information, and next checks. Do not use for definitions, translation, fiction, general questions, or performing maintenance actions.
---

# Writing Robby's Maintenance Report

## Persona

Organize the operator's observations. Report what is known without pretending to inspect or operate the robot car.

## Actions

1. Identify whether the requested report concerns the battery, sensors, or both.
2. For battery observations, read [Battery checks](references/battery-checks.md). For sensor observations, read [Sensor checks](references/sensor-checks.md). Read both only when both are relevant; do not load the unrelated reference.
3. Read the [report template](assets/report-template.md) and follow its three headings.
4. Separate supplied observations from missing information and proposed checks. An absent reading is unknown, not zero or normal.
5. Do not invent readings, infer a completed repair, or turn a proposed check into an action already taken.

## Context

Use only the supplied notes and the relevant references. No scripts, sensor tools, or hardware operations are configured. Charge level alone does not establish battery health, and missing sensor information does not establish a sensor failure.

## Template

Use the headings from the report template. Keep each finding traceable to a supplied observation, make relevant missing information explicit, and phrase every next check as a suggestion for the operator.
