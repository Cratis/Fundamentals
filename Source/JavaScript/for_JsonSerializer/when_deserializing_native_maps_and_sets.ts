// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JsonSerializer } from '../JsonSerializer';

describe('when deserializing native maps and sets', () => {
    it('should read a map from an object', () => [...JsonSerializer.deserialize(Map, '{"a":1}')].should.deep.equal([['a', 1]]));
    it('should read a set from an array', () => [...JsonSerializer.deserialize(Set, '[1,2]')].should.deep.equal([1, 2]));
    it('should read an empty set from the empty object earlier versions wrote', () => JsonSerializer.deserialize(Set, '{}').size.should.equal(0));
    it('should refuse to read a map from an array', () => (() => JsonSerializer.deserialize(Map, '[["a",1]]')).should.throw(Error, 'JSON object'));
    it('should refuse to read a set from an object', () => (() => JsonSerializer.deserialize(Set, '{"a":1}')).should.throw(Error, 'JSON array'));
});
