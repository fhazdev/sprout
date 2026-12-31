import { expect, it } from 'vitest'
import { roundUp } from './ColumnChart'
import { bytes, dollars, duration, fullDay, hour, percent, requests, shortDay } from './format'

it.each([
  [0.4, '0.4 ms'],
  [640, '640 ms'],
  [1240, '1.2 s'],
  [210_000, '3.5 min'],
])('writes %d ms as %s', (ms, text) => {
  expect(duration(ms)).toBe(text)
})

it.each([
  [0, '0 bytes'],
  [31_457_280, '31.5 MB'],
  [1_000_000_000, '1 GB'],
  [5e12, '5,000 GB'],
])('writes %d bytes as %s', (size, text) => {
  expect(bytes(size)).toBe(text)
})

it('never makes a small share look like none', () => {
  expect([0, 0.0004, 0.0123, 1].map(percent)).toEqual(['0%', 'under 0.1%', '1.2%', '100%'])
})

it('writes counts and money', () => {
  expect(requests(1)).toBe('1 request')
  expect(requests(1234)).toBe('1,234 requests')
  expect(dollars(0.42)).toBe('$0.42')
})

it('keeps the day and hour as the API sent them, wherever the browser is', () => {
  expect(shortDay('2027-03-09')).toBe('Mar 9')
  expect(fullDay('2027-03-09T00:00:00')).toBe('Mar 9, 2027')
  expect(hour('2027-03-09T23:00:00')).toBe('Tue, Mar 9, 11 PM')
})

it.each([
  [0, 1],
  [1, 1],
  [3, 5],
  [11, 20],
  [0.03, 0.05],
  [100, 100],
])('ends the axis for %d at %d', (value, top) => {
  expect(roundUp(value)).toBeCloseTo(top)
})
