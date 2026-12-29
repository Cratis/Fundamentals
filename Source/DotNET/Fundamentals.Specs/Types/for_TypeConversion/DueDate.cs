// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Cratis.Concepts;

namespace Cratis.Types.for_TypeConversion;

public record DueDate(DateOnly Value) : ConceptAs<DateOnly>(Value);
