import test from 'node:test'
import assert from 'node:assert/strict'
import {researchPayload,money} from './api.js'
const form={title:'Research',latitude:'12.33',longitude:'76.55',radiusKm:'5',propertyType:'ResidentialPlot',area:'1500',price:'3000000',years:'10',rates:'4,8,12'}
test('normalizes research form numbers and scenario rates',()=>{const x=researchPayload(form);assert.equal(x.areaSqFt,1500);assert.equal(x.quotedPrice,3000000);assert.deepEqual(x.growthRates,[4,8,12])})
test('optional prices and scenarios stay null/empty',()=>{const x=researchPayload({...form,area:'',price:'',rates:''});assert.equal(x.areaSqFt,null);assert.equal(x.quotedPrice,null);assert.equal(x.years,null);assert.deepEqual(x.growthRates,[])})
test('invalid coordinates and scenario lists are rejected',()=>{assert.throws(()=>researchPayload({...form,latitude:''}));assert.throws(()=>researchPayload({...form,rates:'4,,8'}))})
test('missing money is not zero',()=>assert.equal(money(null),'—'))
