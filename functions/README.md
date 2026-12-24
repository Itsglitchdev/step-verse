# StepVerse Firebase functions

The ranking trigger reads the saved journey, verifies that the handle belongs to the save owner,
excludes simulated steps, and enforces daily limits before publishing rankings.

This validates what the game reports and centralizes ranking writes. It cannot attest that a
person physically walked the steps a phone reported.

Deploy the functions to `stepverse-50cb4` and verify a cloud save publishes a ranking before
publishing the companion database rules, which disable direct client ranking writes.
