export type AuthStackParamList = {
  Login: undefined;
  Register: undefined;
};

export type AdminStackParamList = {
  AdminHome: undefined;
  BrandList: undefined;
  BrandForm: { id?: number };
  CategoryList: undefined;
  CategoryForm: { id?: number };
  TagList: undefined;
  TagForm: { id?: number };
};

export type ProductsStackParamList = {
  ProductList: undefined;
  ProductDetail: { id: number };
  ProductForm: { id?: number };
};

/** Ekrany adresów są używane w dwóch stosach: Customers (admin) i Account (klient). */
export type AddressRoutesParamList = {
  AddressList: { customerId: number };
  AddressForm: { customerId: number; id?: number };
};

export type CustomersStackParamList = {
  CustomerList: undefined;
  CustomerDetail: { id: number };
  CustomerForm: { id?: number };
} & AddressRoutesParamList;

export type AccountStackParamList = {
  AccountHome: undefined;
} & AddressRoutesParamList;

export type OrdersStackParamList = {
  OrderList: undefined;
  OrderDetail: { id: number };
  CreateOrder: undefined;
};

export type RootTabParamList = {
  Products: undefined;
  Orders: undefined;
  Customers: undefined;
  Admin: undefined;
  Account: undefined;
};
