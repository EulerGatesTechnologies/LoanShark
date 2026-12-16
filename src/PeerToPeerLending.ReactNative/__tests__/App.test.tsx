import React from 'react';
import ReactTestRenderer from 'react-test-renderer';
import App from '../App';

jest.setTimeout(15000);

jest.mock('@fluentui/react-native', () => {
  const ReactNative = require('react-native');
  const ReactModule = require('react');

  return {
    ButtonV1: ({ children, onClick, ...props }: Record<string, unknown>) =>
      ReactModule.createElement(ReactNative.Pressable, { ...props, onPress: onClick }, children),
    TextV1: ReactNative.Text,
  };
});

jest.mock('react-native-safe-area-context', () => {
  const ReactNative = require('react-native');
  const ReactModule = require('react');

  return {
    SafeAreaProvider: ({ children }: { children: React.ReactNode }) =>
      ReactModule.createElement(ReactNative.View, null, children),
    SafeAreaView: ReactNative.View,
  };
});

const renderApp = async () => {
  let renderer: ReturnType<typeof ReactTestRenderer.create> | undefined;
  await ReactTestRenderer.act(() => {
    renderer = ReactTestRenderer.create(<App />);
  });
  if (!renderer) {
    throw new Error('The sample application did not render.');
  }
  return renderer;
};

const flattenText = (node: unknown): string => {
  if (typeof node === 'string' || typeof node === 'number') {
    return String(node);
  }
  if (Array.isArray(node)) {
    return node.map(flattenText).join(' ');
  }
  if (node !== null && typeof node === 'object' && 'children' in node) {
    return flattenText(node.children);
  }
  return '';
};

const collectText = (renderer: ReturnType<typeof ReactTestRenderer.create>) =>
  flattenText(renderer.toJSON());

test('shows explainable sample matches for a valid request', async () => {
  const renderer = await renderApp();

  await ReactTestRenderer.act(() => {
    renderer.root.findByProps({ accessibilityLabel: 'Find sample matches' }).props.onClick();
  });

  const screenText = collectText(renderer);
  const compactText = screenText.replace(/[,\s\u00a0\u202f]/g, '');
  expect(screenText).toContain('Demonstration only.');
  expect(compactText).toContain('Possibleamount:R4000');
  expect(screenText).toContain('The offer and request name the same area.');
  expect(compactText).toContain('Possibleamount:R2500');
  expect(screenText).not.toContain('22%');
});

test('localizes input validation when isiZulu is selected', async () => {
  const renderer = await renderApp();

  await ReactTestRenderer.act(() => {
    renderer.root.findByProps({ accessibilityLabel: 'isiZulu' }).props.onClick();
  });
  await ReactTestRenderer.act(() => {
    renderer.root.findByProps({ accessibilityLabel: 'Inani eliceliwe (R)' }).props.onChangeText('');
  });
  await ReactTestRenderer.act(() => {
    renderer.root.findByProps({ accessibilityLabel: 'Thola okufanayo kwesibonelo' }).props.onClick();
  });

  expect(collectText(renderer)).toContain('Faka inani elingaphezu kuka-R0');
});
