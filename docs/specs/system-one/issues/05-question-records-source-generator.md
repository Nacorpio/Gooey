# 05: Question records through a source generator

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** a developer declares the questions as a C# record, marking properties as noul, choice or score questions, and gets a typed instance of that record back from one call, as in the spec's planned API. A source generator turns the record into the request and the response into the record, the same way Commands become schemas (ADR-0010), with no reflection.

- [ ] Properties marked as noul, choice or score questions generate the matching question in the request.
- [ ] A choice over an enum uses the enum members as options, and their XML documentation as each option's criteria.
- [ ] A score question takes its scale labels from the attribute.
- [ ] A generic decide call returns the filled record.
- [ ] The generator reports clear compile-time diagnostics for invalid records, such as a choice over a type that is not an enum or a scale with more than 10 levels.
- [ ] Generator tests check the generated request for a sample record, and the smoke app from ticket 02 uses a generated record under NativeAOT.
