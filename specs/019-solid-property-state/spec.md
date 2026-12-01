# Responsibility evidence for stored properties

As a reviewer I can see when methods delegate through the same instance property, and can trace each reported group to its own type declaration.

- S connects methods that access the same directly declared auto-property on the current instance in a measurable part. Plain stored properties count even when there are no explicit fields.
- A computed getter, an abstract or static member, a property on another instance and an excluded partial declaration cannot supply this connection. The ordinary field-based cohesion metric retains its definition.
- Two independent declarations with the same full name keep their own evidence locations.
- Compare all five sections on the same consumer snapshot and the analyzer's repository. For the analyzer inspect O again with both built projects.
