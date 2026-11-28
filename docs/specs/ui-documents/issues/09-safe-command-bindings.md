# 09: Safe Command bindings

Status: ready-for-agent
Type: task
Blocked by: 07, components 02 (Button)

**What to build:** a document wires Buttons to the Commands its Vocabulary offers.

- [ ] A Vocabulary lists the Commands its documents may bind; the Vocabulary schema includes each Command's name, description and parameter schema.
- [ ] Command arguments are literals or bindings to state values and Data Sources.
- [ ] Until Stage 5, a Vocabulary may list only Commands that need no confirmation; listing any other fails when the Vocabulary is built, naming the Command and its Command Risk.
- [ ] Binding a Command outside the Vocabulary is an error.
- [ ] Tests click a Button in the headless window and assert which Command ran with which arguments.
